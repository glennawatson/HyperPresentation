// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Draws runs of frames on a Vulkan backend: clears, fills, pictures made, written and let go mid-run, clips, fades, kept groups,
/// resizes and a window that takes dmabufs. Frames of whole pixels must match the CPU backend drawing the same. Skips without a
/// Vulkan driver.
/// </summary>
public sealed class VulkanFrameSequenceFuzzTests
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
    private enum Kind
    {
        /// <summary>Clears the frame.</summary>
        Clear = 0,

        /// <summary>Fills an area.</summary>
        Fill = 1,

        /// <summary>Draws a picture at its own size.</summary>
        Picture = 2,

        /// <summary>Draws a picture stretched into an area.</summary>
        Stretched = 3,

        /// <summary>Clips to an area.</summary>
        Clip = 4,

        /// <summary>Stops clipping.</summary>
        Unclip = 5,

        /// <summary>Sets the opacity.</summary>
        Fade = 6,

        /// <summary>Starts a kept group.</summary>
        BeginKept = 7,

        /// <summary>Ends a kept group.</summary>
        EndKept = 8,
    }

    /// <summary>What one step of a run does.</summary>
    private enum Act
    {
        /// <summary>Draws the frame held again.</summary>
        Draw = 0,

        /// <summary>Draws a new frame.</summary>
        Change = 1,

        /// <summary>Changes the frame's size, to none sometimes.</summary>
        Resize = 2,

        /// <summary>Writes a picture again.</summary>
        Write = 3,

        /// <summary>Lets a picture go and makes another.</summary>
        Replace = 4,

        /// <summary>Gives the backend a window that takes dmabufs.</summary>
        Window = 5,
    }

    /// <summary>Gets one draw.</summary>
    private static Gen<Draw> Draws { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Kind.Fill, Kind.Picture)), (FuzzCounts.Rare, Gen.Enum<Kind>())),
        Gen.Select(Gen.Int[-1, Cells], Gen.Int[-1, Cells], Gen.Int[0, Cells], Gen.Int[0, Cells], static (x, y, width, height) => new LayoutRect(x * Cell, y * Cell, width * Cell, height * Cell)),
        Gen.Frequency((FuzzCounts.Common, Gen.UInt.Select(static color => color | Alpha)), (FuzzCounts.Rare, Gen.UInt)),
        Gen.Int[0, Slots - 1],
        Gen.OneOf(0.0, Half, 1.0),
        static (kind, area, color, slot, opacity) => new Draw(kind, area, color, slot, opacity));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Act.Draw, Act.Change)), (FuzzCounts.Rare, Gen.Enum<Act>())),
        Draws.Array[0, MostDraws],
        Gen.Int[0, Cells],
        Gen.Int[0, Cells],
        Gen.Int[0, Slots - 1],
        static (act, draws, width, height, slot) => new Step(act, draws, width, height, slot));

    /// <summary>Gets the sides of the pictures, now and then a large one.</summary>
    private static Gen<int> Sides { get; } = Gen.Frequency((FuzzCounts.Common, Gen.Int[1, Cell + Cell + Cell]), (FuzzCounts.Rare, Gen.Int[LargePicture - Cell, LargePicture]));

    /// <summary>Verifies every run draws without failing, and every frame of whole pixels matches the CPU backend.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_MatchesTheCpuBackend()
    {
        using (var probe = VulkanContext.TryCreate())
        {
            if (probe is null)
            {
                Skip.Test("This machine has no Vulkan driver.");
                return;
            }
        }

        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Sides.Array[Slots], Gen.Int[1, Cells], Gen.Int[1, Cells]).Sample(
            (steps, sides, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps, sides, width, height);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Runs the steps on a Vulkan backend and a CPU backend.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="sides">The pictures' sides.</param>
    /// <param name="width">The first width in cells.</param>
    /// <param name="height">The first height in cells.</param>
    /// <returns><see langword="true"/> when every frame matched.</returns>
    private static bool Run(Step[] steps, int[] sides, int width, int height)
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            return false;
        }

        using var gpu = new Screen(new VulkanRenderBackend(context), sides);
        var presented = Array.Empty<byte>();
        using var cpu = new Screen(new CpuRenderBackend((pixels, _, _) => presented = pixels.ToArray()), sides);
        var size = new SurfaceSize(width * Cell, height * Cell);
        gpu.Backend.Resize(size);
        cpu.Backend.Resize(size);
        Draw[] frame = [];
        var shown = false;
        var exact = true;
        foreach (var step in steps)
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
                    gpu.Replace(step.Slot, sides[step.Height % Slots]);
                    cpu.Replace(step.Slot, sides[step.Height % Slots]);
                    break;
                }

                case Act.Window:
                {
                    // Frames go to the window from now on, so they are no longer there to read.
                    shown |= ((VulkanRenderBackend)gpu.Backend).TryPresentToDmabufWindow(new RecordingDmabufWindow());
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
                    if (!shown && exact && !size.IsEmpty && !Same((VulkanRenderBackend)gpu.Backend, presented, size))
                    {
                        return false;
                    }

                    break;
                }
            }
        }

        return true;
    }

    /// <summary>Says whether the GPU's frame is the CPU's.</summary>
    /// <param name="gpu">The GPU backend.</param>
    /// <param name="cpu">The CPU backend's pixels.</param>
    /// <param name="size">The frame's size.</param>
    /// <returns><see langword="true"/> when no byte differs by more than rounding.</returns>
    private static bool Same(VulkanRenderBackend gpu, byte[] cpu, SurfaceSize size)
    {
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        gpu.ReadPixels(pixels);
        return cpu.Length == pixels.Length && BackendParityFrame.MaxDifference(cpu, pixels) <= BackendParityFrame.Tolerance;
    }

    /// <summary>A backend and its pictures.</summary>
    private sealed class Screen : IDisposable
    {
        /// <summary>The colour every frame is first cleared to.</summary>
        private const uint Opaque = 0xFF000000;

        /// <summary>The most a picture's colour moves with each write.</summary>
        private const int Shade = 37;

        /// <summary>The pictures.</summary>
        private readonly IRenderSurface[] _pictures = new IRenderSurface[Slots];

        /// <summary>Initializes a new instance of the <see cref="Screen"/> class.</summary>
        /// <param name="backend">The backend, which this owns.</param>
        /// <param name="sides">The pictures' sides.</param>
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

        /// <summary>Writes a picture as opaque bands.</summary>
        /// <param name="slot">The picture.</param>
        /// <param name="version">Chooses its colours.</param>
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

        /// <summary>Lets a picture go and makes another.</summary>
        /// <param name="slot">The picture.</param>
        /// <param name="side">The new picture's side.</param>
        public void Replace(int slot, int side)
        {
            _pictures[slot].Dispose();
            _pictures[slot] = Backend.Surfaces.Create(side, side);
            Write(slot, 1);
        }

        /// <summary>Draws one frame, which starts with an opaque clear.</summary>
        /// <param name="draws">The draws.</param>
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
        /// <returns>Whether a kept group is open after it.</returns>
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

    /// <summary>One draw.</summary>
    /// <param name="Kind">What it does.</param>
    /// <param name="Area">Where.</param>
    /// <param name="Color">Its colour.</param>
    /// <param name="Slot">Its picture.</param>
    /// <param name="Opacity">Its opacity.</param>
    private sealed record Draw(Kind Kind, LayoutRect Area, uint Color, int Slot, double Opacity);

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Draws">The new frame.</param>
    /// <param name="Width">A width in cells, or a version.</param>
    /// <param name="Height">A height in cells, or a picture's size.</param>
    /// <param name="Slot">The picture.</param>
    private sealed record Step(Act Act, Draw[] Draws, int Width, int Height, int Slot)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Act} {Width}x{Height} slot {Slot} [{string.Join("; ", (object[])Draws)}]";
    }
}
