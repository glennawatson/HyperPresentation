// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Draws runs of frames that differ by a few draws, as a window does, and checks each frame the CPU backend presents against the
/// same frame drawn on a backend of its own. Large fills, scaled pictures repeated between frames, kept groups, clips, fades,
/// pictures written between frames and resizes all take the backend's shortcuts, which must never change a pixel.
/// </summary>
public sealed class CpuFrameSequenceFuzzTests
{
    /// <summary>The largest side of a frame, larger than the smallest fill held back.</summary>
    private const int LargeSide = 160;

    /// <summary>The side of a cell of the coarse grid places are chosen on.</summary>
    private const int Cell = 32;

    /// <summary>The cells a place may start at, from one before the frame.</summary>
    private const int Cells = 4;

    /// <summary>The most cells a place spans.</summary>
    private const int Span = 5;

    /// <summary>How far before the frame any place may start.</summary>
    private const double Before = -64;

    /// <summary>How much smaller each step of a resize makes the frame.</summary>
    private const int ResizeStep = 7;

    /// <summary>A half opacity.</summary>
    private const double Half = 0.5;

    /// <summary>A mostly opaque opacity.</summary>
    private const double Mostly = 0.75;

    /// <summary>The pictures a run draws.</summary>
    private const int Pictures = 3;

    /// <summary>The most draws in the first frame.</summary>
    private const int MostDraws = 14;

    /// <summary>The most frames after the first.</summary>
    private const int MostFrames = 8;

    /// <summary>A colour with no alpha, as a window clears to before drawing a shaped frame.</summary>
    private const uint SeeThroughColor = 0x00000AA8U;

    /// <summary>The opaque colour of the fills the see-through clear test draws.</summary>
    private const uint SeeThroughClearFill = 0xFF102030U;

    /// <summary>The largest colour with no alpha.</summary>
    private const uint MostSeeThrough = 0x00FFFFFFU;

    /// <summary>The sides of the pictures, the last with see-through pixels.</summary>
    private static readonly int[] Sides = [96, 40, 24];

    /// <summary>The kinds of draw.</summary>
    private enum Kind
    {
        /// <summary>Clears the frame.</summary>
        Clear = 0,

        /// <summary>Fills an area.</summary>
        Fill = 1,

        /// <summary>Draws a picture.</summary>
        Picture = 2,

        /// <summary>Clips to an area.</summary>
        Clip = 3,

        /// <summary>Stops clipping.</summary>
        Unclip = 4,

        /// <summary>Sets the opacity.</summary>
        Fade = 5,

        /// <summary>Starts a kept group.</summary>
        BeginKept = 6,

        /// <summary>Ends a kept group.</summary>
        EndKept = 7,

        /// <summary>Draws a picture made for this draw and let go at once.</summary>
        Passing = 8,
    }

    /// <summary>The changes one frame makes to the one before.</summary>
    private enum Change
    {
        /// <summary>The same draws again.</summary>
        None = 0,

        /// <summary>One draw replaced.</summary>
        Replace = 1,

        /// <summary>One draw added.</summary>
        Insert = 2,

        /// <summary>One draw removed.</summary>
        Remove = 3,

        /// <summary>A picture written again.</summary>
        Write = 4,

        /// <summary>A new size.</summary>
        Resize = 5,
    }

    /// <summary>Gets any place in or before the frame.</summary>
    private static Gen<double> Places { get; } = Gen.Double[Before, LargeSide];

    /// <summary>Gets any length up to the frame's side.</summary>
    private static Gen<double> Lengths { get; } = Gen.Double[0, LargeSide];

    /// <summary>Gets places a draw covers: whole pixels on a coarse grid, so draws often repeat and overlap, or any numbers.</summary>
    private static Gen<LayoutRect> Areas { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(
            Gen.Int[-1, Cells],
            Gen.Int[-1, Cells],
            Gen.Int[0, Span],
            Gen.Int[0, Span],
            static (x, y, width, height) => new LayoutRect(x * Cell, y * Cell, width * Cell, height * Cell))),
        (FuzzCounts.Rare, Gen.Select(Places, Places, Lengths, Lengths, static (x, y, width, height) => new LayoutRect(x, y, width, height))));

    /// <summary>Gets colours, mostly opaque ones from a few.</summary>
    private static Gen<uint> Colors { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.OneOf(0xFF102030U, 0xFFE0E0E0U, 0xFF00FF00U, 0xFFFFFFFFU)),
        (FuzzCounts.Rare, Gen.UInt));

    /// <summary>Gets one draw.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency(
            (FuzzCounts.Common, Gen.OneOf(Kind.Fill, Kind.Picture)),
            (FuzzCounts.Rare, Gen.Enum<Kind>())),
        Areas,
        Colors,
        Gen.Int[0, Pictures - 1],
        Gen.OneOf(0.0, Half, Mostly, 1.0),
        static (kind, area, color, picture, opacity) => new Step(kind, area, color, picture, opacity));

    /// <summary>Gets the draws of a first frame: any draws, all of them one kept group, or a large fill with pictures over it.</summary>
    private static Gen<Step[]> FirstFrames { get; } = Gen.OneOf(
        Steps.Array[0, MostDraws],
        Steps.Array[0, MostDraws].Select(static draws => (Step[])
            [new(Kind.BeginKept, default, 0, 0, 1), .. draws, new(Kind.EndKept, default, 0, 0, 1)]),
        Gen.Select(Gen.Int[-1, 1], Steps.Array[1, Span], OverAFill));

    /// <summary>Gets the draws frames change to: any draw, or now and then one that a kept group cannot hold.</summary>
    private static Gen<Step> Changed { get; } = Gen.Frequency(
        (FuzzCounts.Common, Steps),
        (FuzzCounts.Rare, Gen.Select(Steps, Gen.OneOf(Kind.Clear, Kind.Fade, Kind.Passing), static (step, kind) => step with { Kind = kind })));

    /// <summary>Gets the draw added to a kept group: often one a group cannot hold, in any colour, see-through ones included.</summary>
    private static Gen<Step> Added { get; } = Gen.Select(
        Steps,
        Gen.OneOf(Kind.Clear, Kind.Fade, Kind.Passing, Kind.Fill, Kind.Picture),
        Gen.OneOf(Colors, Gen.UInt[0, MostSeeThrough]),
        static (step, kind, color) => step with { Kind = kind, Color = color });

    /// <summary>Gets one frame's change.</summary>
    private static Gen<FrameEdit> Edits { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Change.None, Change.Replace, Change.Insert, Change.Remove)), (FuzzCounts.Rare, Gen.Enum<Change>())),
        Gen.Int[0, MostDraws],
        Changed,
        static (change, at, step) => new FrameEdit(change, at, step));

    /// <summary>Gets a run: the size, the first frame and the changes after it.</summary>
    private static Gen<Run> Runs { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.Const(LargeSide)), (FuzzCounts.Rare, Gen.Int[1, LargeSide])),
        FirstFrames,
        Edits.Array[1, MostFrames],
        static (side, first, edits) => new Run(side, first, edits));

    /// <summary>Verifies every frame of a run equals the same frame drawn alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_PresentsWhatEachDrawsAlone()
    {
        var checkedCases = 0;
        Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Matches(run);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a kept group that changes after it was kept, by any draw added to it, still presents what it draws alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDrawAddedToAKeptGroup_PresentsWhatItDrawsAlone()
    {
        // A group is kept after it draws the same for a few frames. A picture let go after its draw has every frame drawn
        // whole, so the group is redrawn often enough to be kept before a draw is added to it.
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, Span], Added, Areas, Gen.Int[0, Span], Gen.Int[1, Span]).Sample(
            (draws, added, passing, at, settled) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Step[] first =
                [
                    new(Kind.BeginKept, default, 0, 0, 1),
                    .. draws,
                    new(Kind.EndKept, default, 0, 0, 1),
                    new(Kind.Passing, passing, 0, 0, 1),
                ];
                var unchanged = new FrameEdit(Change.None, 0, added);
                FrameEdit[] edits = [.. Enumerable.Repeat(unchanged, settled), new(Change.Insert, 1 + (at % draws.Length), added), unchanged];
                return Matches(new(LargeSide, first, edits));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a held clear is narrowed to its margin by any rows that share pixels with it, and kept waiting by any that do not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRows_NarrowAHeldClearOnlyWhenTheyShareIt()
    {
        var checkedCases = 0;
        var edges = Gen.Int[0, Cells];
        Gen.Select(edges, edges, edges, edges).Sample(
            (left, top, right, bottom) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                backend.Resize(new(Cells, Cells));
                var covered = new CoveredFill();
                covered.BeginClear(new(1, 1, Cells - 1, Cells - 1), SeeThroughClearFill);
                var shares = Math.Max(left, 1) < Math.Min(right, Cells - 1) && Math.Max(top, 1) < Math.Min(bottom, Cells - 1);
                return covered.TryNarrowClear(backend, new(left, top, right, bottom)) == shares && covered.IsWaiting == !shares;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a backend answers for its frames, refuses surfaces it did not make and lets a frame end after it closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrame_AnswersForItselfAndRefusesForeignSurfaces()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, LargeSide], Areas, Colors, Gen.Bool).Sample(
            (side, area, color, smooth) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var presented = 0;
                var backend = new CpuRenderBackend((_, _, _) => presented++);
                backend.Resize(new(side, side));
                var answers = backend.Kind == RenderBackendKind.Cpu && backend.IsAlive;
                using var foreign = new ForeignSurface();
                using (var pass = backend.BeginFrame())
                {
                    answers &= pass.Size == new SurfaceSize(side, side) && Refuses(pass, foreign, area, smooth);
                    pass.Clear(color);
                }

                // The same frame again draws nothing, and a frame that ends after its backend closed shows nothing.
                using (var pass = backend.BeginFrame())
                {
                    pass.Clear(color);
                    backend.Dispose();
                }

                var command = new PassCommand(PassCommandKind.Fill, area, color, null, 0, smooth, 1);
                answers &= command.GetHashCode() == (command with { }).GetHashCode();
                return answers && !backend.IsAlive && presented == 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a see-through clear drawn again in part of a frame leaves the pixels of the draws outside that part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SeeThroughClear_InAPartialRedraw_KeepsTheRestOfTheFrame()
    {
        var clear = new Step(Kind.Clear, default, SeeThroughColor, 0, 1);
        var below = new Step(Kind.Fill, new(Cell, Cell * (Cells - 1), Cell, Cell), SeeThroughClearFill, 0, 1);
        var above = new Step(Kind.Fill, new(0, 0, Cell, Cell), SeeThroughClearFill, 0, 1);

        await Assert.That(Matches(new(LargeSide, [clear, below], [new(Change.Insert, 0, above)]))).IsTrue();
    }

    /// <summary>Makes a large opaque fill with pictures drawn over it.</summary>
    /// <param name="corner">Where the fill starts, in cells.</param>
    /// <param name="over">The draws whose places and pictures are drawn over it.</param>
    /// <returns>The draws.</returns>
    private static Step[] OverAFill(int corner, Step[] over)
    {
        var draws = new Step[over.Length + 1];
        draws[0] = new(Kind.Fill, new(corner * Cell, corner * Cell, LargeSide, LargeSide), SeeThroughClearFill, 0, 1);
        for (var i = 0; i < over.Length; i++)
        {
            // A picture drawn at its own size is one the fill can wait for.
            var side = Sides[over[i].Picture];
            draws[i + 1] = over[i] with { Kind = Kind.Picture, Area = new(over[i].Area.X, over[i].Area.Y, side, side) };
        }

        return draws;
    }

    /// <summary>Says whether a frame refuses a surface its backend did not make.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="area">Where it would go.</param>
    /// <param name="smooth">How it would be scaled.</param>
    /// <returns><see langword="true"/> when it is refused.</returns>
    private static bool Refuses(IFramePass pass, IRenderSurface surface, in LayoutRect area, bool smooth)
    {
        try
        {
            pass.DrawSurface(surface, area, smooth);
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Draws a run on one backend and each of its frames on a new one.</summary>
    /// <param name="run">The run.</param>
    /// <returns><see langword="true"/> when every frame matched.</returns>
    private static bool Matches(Run run)
    {
        using var kept = new Screen(run.Side);
        var draws = new List<Step>(run.First);
        var written = new int[Pictures];
        var side = run.Side;
        kept.Draw(draws);
        foreach (var edit in run.Edits)
        {
            side = Apply(edit, draws, kept, written, side);
            kept.Draw(draws);
            using var fresh = new Screen(side);
            for (var picture = 0; picture < Pictures; picture++)
            {
                fresh.Write(picture, written[picture]);
            }

            fresh.Draw(draws);
            if (!kept.Presented.AsSpan().SequenceEqual(fresh.Presented))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Makes one change to the draws or the backend.</summary>
    /// <param name="edit">The change.</param>
    /// <param name="draws">The draws.</param>
    /// <param name="screen">The backend drawing the run.</param>
    /// <param name="written">How often each picture was written.</param>
    /// <param name="side">The frame's side.</param>
    /// <returns>The frame's side after the change.</returns>
    private static int Apply(FrameEdit edit, List<Step> draws, Screen screen, int[] written, int side)
    {
        var at = draws.Count == 0 ? 0 : edit.At % draws.Count;
        switch (edit.Change)
        {
            case Change.Replace when draws.Count > 0:
            {
                draws[at] = edit.Step;
                return side;
            }

            case Change.Insert:
            {
                draws.Insert(at, edit.Step);
                return side;
            }

            case Change.Remove when draws.Count > 0:
            {
                draws.RemoveAt(at);
                return side;
            }

            case Change.Write:
            {
                written[edit.Step.Picture]++;
                screen.Write(edit.Step.Picture, written[edit.Step.Picture]);
                return side;
            }

            case Change.Resize:
            {
                var resized = Math.Max(1, LargeSide - (edit.At * ResizeStep));
                screen.Resize(resized);
                return resized;
            }

            default:
            {
                return side;
            }
        }
    }

    /// <summary>A CPU backend, its pictures and the pixels it presented last.</summary>
    private sealed class Screen : IDisposable
    {
        /// <summary>The bytes of one pixel.</summary>
        private const int PixelBytes = 4;

        /// <summary>The colour every frame is first cleared to.</summary>
        private const uint Opaque = 0xFF000000;

        /// <summary>The bytes one shade of blue spans.</summary>
        private const int ShadeBytes = 16;

        /// <summary>How much greener each picture is than the one before.</summary>
        private const int GreenStep = 60;

        /// <summary>The bytes one shade of red spans.</summary>
        private const int BandBytes = 512;

        /// <summary>How many pixels apart the see-through ones are.</summary>
        private const int ClearEvery = 3;

        /// <summary>The alpha of a see-through pixel.</summary>
        private const byte SeeThrough = 0x80;

        /// <summary>The backend.</summary>
        private readonly CpuRenderBackend _backend;

        /// <summary>The pictures.</summary>
        private readonly IRenderSurface[] _pictures = new IRenderSurface[Pictures];

        /// <summary>Initializes a new instance of the <see cref="Screen"/> class.</summary>
        /// <param name="side">The frame's side.</param>
        public Screen(int side)
        {
            _backend = new((pixels, _, _) => Presented = pixels.ToArray());
            _backend.Resize(new(side, side));
            for (var i = 0; i < Pictures; i++)
            {
                _pictures[i] = _backend.Surfaces.Create(Sides[i], Sides[i]);
                Write(i, 0);
            }
        }

        /// <summary>Gets the pixels of the last frame presented.</summary>
        public byte[] Presented { get; private set; } = [];

        /// <summary>Writes a picture's pixels, which depend on the picture and how often it was written.</summary>
        /// <param name="picture">The picture.</param>
        /// <param name="version">How often it was written.</param>
        public void Write(int picture, int version) =>
            _ = _pictures[picture].Write(
                new PictureContent(picture, version),
                static (target, in content) =>
                {
                    var pixels = target.Pixels;
                    for (var i = 0; i < pixels.Length; i += PixelBytes)
                    {
                        var alpha = content.Picture == Pictures - 1 && (i / PixelBytes) % ClearEvery == 0 ? SeeThrough : byte.MaxValue;
                        var pixel = pixels.Slice(i, PixelBytes);
                        pixel[0] = (byte)((i / ShadeBytes) + content.Version);
                        pixel[1] = (byte)(content.Picture * GreenStep);
                        pixel[^(1 + 1)] = (byte)(i / BandBytes);
                        pixel[^1] = alpha;
                    }

                    return true;
                });

        /// <summary>Changes the frame's size.</summary>
        /// <param name="side">The new side.</param>
        public void Resize(int side) => _backend.Resize(new(side, side));

        /// <summary>Draws one frame, which starts with an opaque clear.</summary>
        /// <param name="draws">The frame's draws.</param>
        public void Draw(List<Step> draws)
        {
            using var pass = _backend.BeginFrame();
            pass.Clear(Opaque);
            var open = false;
            foreach (var step in draws)
            {
                open = Make(pass, step, open);
            }

            if (open)
            {
                pass.EndKeptGroup();
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var picture in _pictures)
            {
                picture.Dispose();
            }

            _backend.Dispose();
        }

        /// <summary>Draws a picture made for this draw and lets it go before the frame ends.</summary>
        /// <param name="pass">The frame.</param>
        /// <param name="step">The draw.</param>
        private void DrawPassing(IFramePass pass, Step step)
        {
            using var passing = _backend.Surfaces.Create(Sides[^1], Sides[^1]);
            pass.DrawSurface(passing, step.Area, (step.Color & 1) != 0);
        }

        /// <summary>Makes one draw.</summary>
        /// <param name="pass">The frame.</param>
        /// <param name="step">The draw.</param>
        /// <param name="open">Whether a kept group is open.</param>
        /// <returns>Whether a kept group is open after it.</returns>
        private bool Make(IFramePass pass, Step step, bool open)
        {
            switch (step.Kind)
            {
                case Kind.Clear:
                {
                    pass.Clear(step.Color);
                    break;
                }

                case Kind.Fill:
                {
                    pass.FillRect(step.Area, step.Color);
                    break;
                }

                case Kind.Picture:
                {
                    pass.DrawSurface(_pictures[step.Picture], step.Area, (step.Color & 1) != 0);
                    break;
                }

                case Kind.Passing:
                {
                    DrawPassing(pass, step);
                    break;
                }

                case Kind.Clip:
                {
                    pass.SetClip(step.Area);
                    break;
                }

                case Kind.Unclip:
                {
                    pass.ClearClip();
                    break;
                }

                case Kind.Fade:
                {
                    pass.SetOpacity(step.Opacity);
                    break;
                }

                case Kind.BeginKept when !open:
                {
                    pass.BeginKeptGroup();
                    return true;
                }

                case Kind.EndKept when open:
                {
                    pass.EndKeptGroup();
                    return false;
                }

                default:
                {
                    break;
                }
            }

            return open;
        }
    }

    /// <summary>One draw.</summary>
    /// <param name="Kind">What it does.</param>
    /// <param name="Area">Where.</param>
    /// <param name="Color">Its colour.</param>
    /// <param name="Picture">Its picture.</param>
    /// <param name="Opacity">Its opacity.</param>
    private sealed record Step(Kind Kind, LayoutRect Area, uint Color, int Picture, double Opacity);

    /// <summary>One change between frames.</summary>
    /// <param name="Change">The change.</param>
    /// <param name="At">Where.</param>
    /// <param name="Step">The new draw.</param>
    private sealed record FrameEdit(Change Change, int At, Step Step);

    /// <summary>A run of frames.</summary>
    /// <param name="Side">The frame's side.</param>
    /// <param name="First">The first frame's draws.</param>
    /// <param name="Edits">The changes of the frames after it.</param>
    private sealed record Run(int Side, Step[] First, FrameEdit[] Edits)
    {
        /// <inheritdoc/>
        public override string ToString() => $"side {Side} first [{string.Join("; ", (object[])First)}] edits [{string.Join("; ", (object[])Edits)}]";
    }

    /// <summary>What a picture is written with.</summary>
    /// <param name="Picture">The picture.</param>
    /// <param name="Version">How often it was written.</param>
    private sealed record PictureContent(int Picture, int Version);
}
