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
/// Generates runs of frames for a GPU backend and draws them beside the CPU backend: clears, fills, pictures made, written and
/// let go mid-run, clips, fades, kept groups, resizes and handing the backend a window. Frames of whole pixels must match.
/// </summary>
internal static class FrameSequences
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The side of a cell of the grid places and sizes are chosen on.</summary>
    private const int Cell = 16;

    /// <summary>The most cells a side of the frame has.</summary>
    private const int Cells = 6;

    /// <summary>The picture slots a run draws.</summary>
    private const int Slots = 3;

    /// <summary>The most draws in a frame.</summary>
    private const int MostDraws = 10;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 12;

    /// <summary>The largest side of a picture larger than the upload buffer starts with.</summary>
    private const int LargePicture = 700;

    /// <summary>A half opacity.</summary>
    private const double Half = 0.5;

    /// <summary>The alpha bits of a colour.</summary>
    private const uint Alpha = 0xFF000000;

    /// <summary>The kinds of draw.</summary>
    internal enum Kind
    {
        /// <summary>Clears the frame.</summary>
        Clear = 0,

        /// <summary>Fills a rectangle.</summary>
        Fill = 1,

        /// <summary>Draws a picture at its own size.</summary>
        Picture = 2,

        /// <summary>Draws a picture stretched to another size.</summary>
        Stretched = 3,

        /// <summary>Clips to a rectangle.</summary>
        Clip = 4,

        /// <summary>Stops clipping.</summary>
        Unclip = 5,

        /// <summary>Fades what is drawn from here on.</summary>
        Fade = 6,

        /// <summary>Starts a group the backend may keep.</summary>
        BeginKept = 7,

        /// <summary>Ends a group the backend may keep.</summary>
        EndKept = 8,
    }

    /// <summary>What a step of a run does.</summary>
    internal enum Act
    {
        /// <summary>Draws the last frame again.</summary>
        Draw = 0,

        /// <summary>Draws a new frame.</summary>
        Change = 1,

        /// <summary>Resizes the backends.</summary>
        Resize = 2,

        /// <summary>Writes a picture's pixels again.</summary>
        Write = 3,

        /// <summary>Lets a picture go and makes another.</summary>
        Replace = 4,

        /// <summary>Hands the GPU backend a window to present to.</summary>
        Window = 5,
    }

    /// <summary>Gets a generator of whole runs.</summary>
    internal static Gen<FrameRun> Runs => Gen.Select(
        Steps.Array[1, MostSteps],
        Sides.Array[Slots],
        Gen.Int[1, Cells],
        Gen.Int[1, Cells],
        static (steps, sides, width, height) => new FrameRun(steps, sides, width, height));

    /// <summary>Gets a generator of draws, mostly fills and pictures so frames overlap.</summary>
    private static Gen<Draw> Draws { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Kind.Fill, Kind.Picture)), (FuzzCounts.Rare, Gen.Enum<Kind>())),
        Gen.Select(Gen.Int[-1, Cells], Gen.Int[-1, Cells], Gen.Int[0, Cells], Gen.Int[0, Cells], static (x, y, width, height) => new LayoutRect(x * Cell, y * Cell, width * Cell, height * Cell)),
        Gen.Frequency((FuzzCounts.Common, Gen.UInt.Select(static color => color | Alpha)), (FuzzCounts.Rare, Gen.UInt)),
        Gen.Int[0, Slots - 1],
        Gen.OneOf(0.0, Half, 1.0),
        static (kind, area, color, slot, opacity) => new Draw(kind, area, color, slot, opacity));

    /// <summary>Gets a generator of the steps of a run, mostly frames.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Act.Draw, Act.Change)), (FuzzCounts.Rare, Gen.Enum<Act>())),
        Draws.Array[0, MostDraws],
        Gen.Int[0, Cells],
        Gen.Int[0, Cells],
        Gen.Int[0, Slots - 1],
        static (act, draws, width, height, slot) => new Step(act, draws, width, height, slot));

    /// <summary>Gets a generator of picture sides, some larger than the upload buffer starts with.</summary>
    private static Gen<int> Sides { get; } = Gen.Frequency((FuzzCounts.Common, Gen.Int[1, Cell + Cell + Cell]), (FuzzCounts.Rare, Gen.Int[LargePicture - Cell, LargePicture]));

    /// <summary>Runs one sequence on a GPU backend and the CPU backend.</summary>
    /// <param name="run">The sequence.</param>
    /// <param name="under">The GPU backend, which is disposed.</param>
    /// <param name="showInWindow">Hands the backend a window, and says whether its frames go there from now on.</param>
    /// <returns><see langword="true"/> when every compared frame matched.</returns>
    internal static bool Match(FrameRun run, GpuBackendUnderTest under, Func<IRenderBackend, bool> showInWindow)
    {
        using var gpu = new Screen(under.Backend, run.Sides);
        var presented = Array.Empty<byte>();
        using var cpu = new Screen(new CpuRenderBackend((pixels, _, _) => presented = pixels.ToArray()), run.Sides);
        var size = new SurfaceSize(run.Width * Cell, run.Height * Cell);
        gpu.Backend.Resize(size);
        cpu.Backend.Resize(size);
        Draw[] frame = [];
        var shown = false;
        var exact = true;
        foreach (var step in run.Steps)
        {
            switch (step.Act)
            {
                case Act.Resize:
                {
                    size = new(step.Width * Cell, step.Height * Cell);
                    gpu.Backend.Resize(size);
                    cpu.Backend.Resize(size);
                    break;
                }

                case Act.Write:
                {
                    gpu.Write(step.Slot, step.Width);
                    cpu.Write(step.Slot, step.Width);
                    break;
                }

                case Act.Replace:
                {
                    gpu.Replace(step.Slot, run.Sides[step.Height % Slots]);
                    cpu.Replace(step.Slot, run.Sides[step.Height % Slots]);
                    break;
                }

                case Act.Window:
                {
                    // Frames go to the window from now on, so they are no longer there to read.
                    shown |= showInWindow(gpu.Backend);
                    break;
                }

                default:
                {
                    frame = step.Act == Act.Change ? step.Draws : frame;

                    // Stretched pictures round differently on each backend, and the GPU fades each draw where the CPU fades the
                    // draws as one layer, so such a frame is not compared.
                    exact = !Array.Exists(frame, static draw => draw.Kind == Kind.Stretched || (draw.Kind == Kind.Fade && draw.Opacity < 1));
                    gpu.Draw(frame);
                    cpu.Draw(frame);
                    if (!shown && exact && !size.IsEmpty && !Same(under.ReadPixels, presented, size))
                    {
                        return false;
                    }

                    break;
                }
            }
        }

        return true;
    }

    /// <summary>Compares the GPU frame with the CPU frame.</summary>
    /// <param name="read">Reads the GPU frame back.</param>
    /// <param name="cpu">The pixels the CPU backend presented.</param>
    /// <param name="size">The size of both.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    private static bool Same(PixelReader read, byte[] cpu, SurfaceSize size)
    {
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        read(pixels);
        return cpu.Length == pixels.Length && BackendParityFrame.MaxDifference(cpu, pixels) <= BackendParityFrame.Tolerance;
    }

    /// <summary>A backend and the pictures it draws.</summary>
    private sealed class Screen : IDisposable
    {
        /// <summary>An opaque black, which each frame starts from.</summary>
        private const uint Opaque = 0xFF000000;

        /// <summary>A multiplier that gives each picture and write its own shade.</summary>
        private const int Shade = 37;

        /// <summary>The pictures.</summary>
        private readonly IRenderSurface[] _pictures = new IRenderSurface[Slots];

        /// <summary>Initializes a new instance of the <see cref="Screen"/> class.</summary>
        /// <param name="backend">The backend.</param>
        /// <param name="sides">The side of each picture.</param>
        public Screen(IRenderBackend backend, int[] sides)
        {
            Backend = backend;
            for (var slot = 0; slot < Slots; slot++)
            {
                _pictures[slot] = backend.Surfaces.Create(sides[slot], sides[slot]);
                Write(slot, 0);
            }
        }

        /// <summary>Gets the backend.</summary>
        public IRenderBackend Backend { get; }

        /// <summary>Writes a picture's pixels.</summary>
        /// <param name="slot">The picture.</param>
        /// <param name="version">Which pixels to write.</param>
        public void Write(int slot, int version) =>
            _ = _pictures[slot].Write(
                (slot + 1) * (version + 1) * Shade,
                static (target, in shade) =>
                {
                    var pixels = target.Pixels;
                    for (var i = 0; i < pixels.Length; i += PixelBytes)
                    {
                        pixels[i] = (byte)(shade + (i / target.Stride));
                        pixels[i + 1] = (byte)shade;
                        pixels[i + PixelBytes - (1 + 1)] = (byte)(i / PixelBytes);
                        pixels[i + PixelBytes - 1] = byte.MaxValue;
                    }

                    return true;
                });

        /// <summary>Lets a picture go and makes another in its slot.</summary>
        /// <param name="slot">The picture.</param>
        /// <param name="side">The new side.</param>
        public void Replace(int slot, int side)
        {
            _pictures[slot].Dispose();
            _pictures[slot] = Backend.Surfaces.Create(side, side);
            Write(slot, 1);
        }

        /// <summary>Draws a frame.</summary>
        /// <param name="draws">What it draws.</param>
        public void Draw(Draw[] draws)
        {
            using var pass = Backend.BeginFrame();
            pass.Clear(Opaque);
            var open = false;
            foreach (var draw in draws)
            {
                open = Make(pass, draw, open);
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

            Backend.Dispose();
        }

        /// <summary>Makes one draw.</summary>
        /// <param name="pass">The frame.</param>
        /// <param name="draw">The draw.</param>
        /// <param name="open">Whether a kept group is open.</param>
        /// <returns>Whether a kept group is open afterwards.</returns>
        private bool Make(IFramePass pass, Draw draw, bool open)
        {
            var picture = _pictures[draw.Slot];
            switch (draw.Kind)
            {
                case Kind.Clear:
                {
                    pass.Clear(draw.Color);
                    break;
                }

                case Kind.Fill:
                {
                    pass.FillRect(draw.Area, draw.Color);
                    break;
                }

                case Kind.Picture:
                {
                    pass.DrawSurface(picture, new(draw.Area.X, draw.Area.Y, picture.Width, picture.Height), (draw.Color & 1) != 0);
                    break;
                }

                case Kind.Stretched:
                {
                    pass.DrawSurface(picture, draw.Area, (draw.Color & 1) != 0);
                    break;
                }

                case Kind.Clip:
                {
                    pass.SetClip(draw.Area);
                    break;
                }

                case Kind.Unclip:
                {
                    pass.ClearClip();
                    break;
                }

                case Kind.Fade:
                {
                    pass.SetOpacity(draw.Opacity);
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

    /// <summary>A sequence of frames.</summary>
    /// <param name="Steps">What happens.</param>
    /// <param name="Sides">The side of each picture.</param>
    /// <param name="Width">The width in cells to start at.</param>
    /// <param name="Height">The height in cells to start at.</param>
    internal sealed record FrameRun(Step[] Steps, int[] Sides, int Width, int Height)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Width}x{Height} sides {string.Join(',', Sides)}: {string.Join(" | ", (object[])Steps)}";
    }

    /// <summary>One draw of a frame.</summary>
    /// <param name="Kind">What is drawn.</param>
    /// <param name="Area">Where.</param>
    /// <param name="Color">The colour.</param>
    /// <param name="Slot">The picture.</param>
    /// <param name="Opacity">The opacity.</param>
    internal sealed record Draw(Kind Kind, LayoutRect Area, uint Color, int Slot, double Opacity);

    /// <summary>One step of a run.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Draws">The frame a change draws.</param>
    /// <param name="Width">The width in cells a resize asks for, or the version a write gives.</param>
    /// <param name="Height">The height in cells a resize asks for, or which side a new picture has.</param>
    /// <param name="Slot">The picture written or replaced.</param>
    internal sealed record Step(Act Act, Draw[] Draws, int Width, int Height, int Slot)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Act} {Width}x{Height} slot {Slot} [{string.Join("; ", (object[])Draws)}]";
    }
}
