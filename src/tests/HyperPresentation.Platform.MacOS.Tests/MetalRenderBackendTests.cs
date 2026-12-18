// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// Draws the same frame with the CPU backend and the Metal backend and compares the pixels, and drives the backend's lifecycle. The
/// tests run on a Mac whose GPU Metal can use and skip elsewhere. Each scenario returns an empty string when it worked, or what failed.
/// </summary>
public sealed class MetalRenderBackendTests
{
    /// <summary>Why a test skips on a Mac with no GPU.</summary>
    private const string NoGpu = "This Mac has no GPU Metal can use.";

    /// <summary>The side of the small frames in pixels.</summary>
    private const int Side = 16;

    /// <summary>Half the side of the small frames, in pixels.</summary>
    private const double HalfSide = 8;

    /// <summary>The side of the larger frame a layer is resized to.</summary>
    private const int LargeSide = 32;

    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The side of a tile in pixels.</summary>
    private const int TileSide = 4;

    /// <summary>Opaque red as the app writes a colour.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Opaque green as the app writes a colour.</summary>
    private const uint Green = 0xFF00FF00;

    /// <summary>Opaque blue as the app writes a colour.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>How many small fills make a frame with more vertices than the first vertex buffer holds.</summary>
    private const int ManyFills = 3000;

    /// <summary>How many frames follow each other without a wait.</summary>
    private const int InFlightFrames = 12;

    /// <summary>The value of every byte of the tile in the first of those frames.</summary>
    private const byte FirstShade = 20;

    /// <summary>How much the value grows frame to frame.</summary>
    private const byte ShadeStep = 10;

    /// <summary>The most a channel may differ from the tile's value after blending.</summary>
    private const int Rounding = 2;

    /// <summary>Every other frame is a large one.</summary>
    private const int Alternate = 2;

    /// <summary>The byte of the pixel in the middle of the frame.</summary>
    private const int MiddlePixel = ((Side / Alternate * Side) + (Side / Alternate)) * BytesPerPixel;

    /// <summary>The offset of the red byte in BGRA.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the green byte in BGRA.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the alpha byte in BGRA.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The value of a full channel.</summary>
    private const byte Full = 255;

    /// <summary>The byte of the first pixel inside the clip that a channel is read at: the pixel is two rows and two columns in.</summary>
    private const int InsideClip = ((2 * Side) + 2) * BytesPerPixel;

    /// <summary>The byte of the last pixel of the frame, which lies outside the clip.</summary>
    private const int OutsideClip = (((Side - 1) * Side) + (Side - 1)) * BytesPerPixel;

    /// <summary>The place and side of the clip, which starts left of and above the frame.</summary>
    private const double ClipStart = -8;

    /// <summary>The side of the clip in pixels.</summary>
    private const double ClipSide = 16;

    /// <summary>The opacity of the faded fill.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The scenarios the tests run.</summary>
    private enum Scenario
    {
        /// <summary>The backend reports itself and resizes.</summary>
        Resizes = 0,

        /// <summary>A disposed backend refuses.</summary>
        Disposed = 1,

        /// <summary>A small buffer is refused.</summary>
        SmallBuffer = 2,

        /// <summary>The frame pass serves frames.</summary>
        FramePass = 3,

        /// <summary>A clear after drawing fills the frame.</summary>
        ClearAfterDrawing = 4,

        /// <summary>A large frame grows the vertex buffer.</summary>
        LargeFrame = 5,

        /// <summary>A clip limits drawing.</summary>
        Clip = 6,

        /// <summary>Many frames follow each other with a tile rewritten between them and no wait.</summary>
        FramesInFlight = 7,

        /// <summary>A tile disposed after it was drawn into a frame and before the frame is presented draws nothing.</summary>
        TileDisposedBeforePresent = 8,
    }

    /// <summary>A tile drawn unscaled, a tile scaled up two times and a solid fill land on the same pixels in both backends.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuFrameMatchesTheCpuFrame()
    {
        var gpuPixels = DrawOnMetal(BackendParityFrame.Draw);
        if (gpuPixels is null)
        {
            Skip.Test(NoGpu);
            return;
        }

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawOnCpu(), gpuPixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>Draws that overlap in a fading layer fade as one, as they do on the CPU backend.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuLayersFadeAsOnTheCpu()
    {
        var gpuPixels = DrawOnMetal(BackendParityFrame.DrawLayers);
        if (gpuPixels is null)
        {
            Skip.Test(NoGpu);
            return;
        }

        await Assert.That(BackendParityFrame.MaxDifference(BackendParityFrame.DrawLayersOnCpu(), gpuPixels)).IsLessThanOrEqualTo(BackendParityFrame.Tolerance);
    }

    /// <summary>The backend says what it is, takes sizes, ignores a size it already has, and goes empty and dead as it should.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task BackendReportsItselfAndResizes() => Check(Scenario.Resizes);

    /// <summary>A disposed backend refuses to resize, to start a frame and to read pixels.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task DisposedBackendRefuses() => Check(Scenario.Disposed);

    /// <summary>A buffer too small for the frame is refused.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task SmallBufferIsRefused() => Check(Scenario.SmallBuffer);

    /// <summary>The same pass serves every frame, a surface from another backend is refused, and a frame with no clear draws over what is there.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task FramePassServesFramesAndRefusesForeignSurfaces() => Check(Scenario.FramePass);

    /// <summary>A clear after other drawing clears the whole frame.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task ClearAfterDrawingFillsTheFrame() => Check(Scenario.ClearAfterDrawing);

    /// <summary>A frame with more vertices than the first buffer holds makes a larger buffer, and a tile disposed after one frame is released by the next.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task LargeFramesGrowTheVertexBufferAndTilesAreReleased() => Check(Scenario.LargeFrame);

    /// <summary>Drawing is limited to the clip, whose edge may lie outside the frame.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task ClipLimitsDrawing() => Check(Scenario.Clip);

    /// <summary>
    /// Frames drawn one after another with a tile rewritten and the vertex count changing between them show the last frame whole: the
    /// CPU does not overwrite a vertex buffer or a texture the GPU still reads. The GPU's timing decides whether a failure shows, so a
    /// pass proves little on its own and a failure is real.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public Task FramesInFlightShowTheLastFrame() => Check(Scenario.FramesInFlight);

    /// <summary>A tile disposed after it was drawn into a frame and before the frame is presented is skipped, not drawn as a white box.</summary>
    /// <returns>A task.</returns>
    [Test]
    public Task TileDisposedBeforePresentDrawsNothing() => Check(Scenario.TileDisposedBeforePresent);

    /// <summary>A backend that draws into a layer presents each frame, takes a new size, and cannot be read back.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LayerBackendPresentsFrames()
    {
        var failure = DrawIntoLayer();
        if (failure is null)
        {
            Skip.Test(NoGpu);
            return;
        }

        await Assert.That(failure).IsEqualTo(string.Empty);
    }

    /// <summary>Runs a scenario on a texture backend, skipping when this is not a Mac or the Mac has no GPU.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>A task.</returns>
    private static async Task Check(Scenario scenario)
    {
        var failure = Execute(scenario);
        if (failure is null)
        {
            Skip.Test(NoGpu);
            return;
        }

        await Assert.That(failure).IsEqualTo(string.Empty);
    }

    /// <summary>Starts a backend and runs a scenario on it.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>An empty string when it worked, what failed otherwise, or <see langword="null"/> when the machine has no GPU Metal can use.</returns>
    private static string? Execute(Scenario scenario)
    {
        var gpu = Start(null);
        if (gpu is null)
        {
            return null;
        }

        try
        {
            return scenario switch
            {
                Scenario.Resizes => Resizes(gpu),
                Scenario.Disposed => Disposed(gpu),
                Scenario.SmallBuffer => SmallBuffer(gpu),
                Scenario.FramePass => FramePass(gpu),
                Scenario.ClearAfterDrawing => ClearAfterDrawing(gpu),
                Scenario.LargeFrame => LargeFrame(gpu),
                Scenario.FramesInFlight => FramesInFlight(gpu),
                Scenario.TileDisposedBeforePresent => TileDisposedBeforePresent(gpu),
                _ => Clip(gpu),
            };
        }
        finally
        {
            gpu.Dispose();
        }
    }

    /// <summary>Starts a backend.</summary>
    /// <param name="layer">The layer, or <see langword="null"/> for a texture.</param>
    /// <returns>The backend, or <see langword="null"/> when the machine has no GPU Metal can use.</returns>
    private static MetalRenderBackend? Start(CAMetalLayer? layer)
    {
        try
        {
            return new(layer is null ? ObjectiveCObject.None : layer.Object);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Checks what the backend reports about itself and how it resizes.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string Resizes(MetalRenderBackend gpu)
    {
        SurfaceSize square = new(Side, Side);
        if (gpu.Kind != RenderBackendKind.Metal || gpu.Surfaces is null || !gpu.IsAlive || !gpu.Size.IsEmpty)
        {
            return "The new backend reported itself wrongly.";
        }

        // A frame with no size has nothing to draw, so presenting it does nothing.
        gpu.BeginFrame().Dispose();
        gpu.Resize(square);
        gpu.Resize(square);
        if (gpu.Size != square)
        {
            return "The backend did not take its size.";
        }

        gpu.Resize(new(0, Side));
        if (!gpu.Size.IsEmpty)
        {
            return "An empty size was kept.";
        }

        gpu.Dispose();
        return gpu.IsAlive ? "The backend is alive after it was disposed." : string.Empty;
    }

    /// <summary>Checks that a disposed backend refuses.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string Disposed(MetalRenderBackend gpu)
    {
        gpu.Dispose();
        return Refuses<ObjectDisposedException>(() => gpu.Resize(new(Side, Side)))
            && Refuses<ObjectDisposedException>(() => gpu.BeginFrame())
            && Refuses<ObjectDisposedException>(() => gpu.ReadPixels(new byte[Side * Side * BytesPerPixel]))
            ? string.Empty
            : "A disposed backend did not refuse.";
    }

    /// <summary>Checks that a buffer too small for the frame is refused.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string SmallBuffer(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        return Refuses<ArgumentOutOfRangeException>(() => gpu.ReadPixels(new byte[BytesPerPixel])) ? string.Empty : "A small buffer was taken.";
    }

    /// <summary>Checks the frame pass.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string FramePass(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        using var foreign = new CpuRenderBackend(static (_, _, _) => { });
        using var foreignTile = foreign.Surfaces.Create(TileSide, TileSide);
        var first = gpu.BeginFrame();
        if (first.Size != gpu.Size || !Refuses<ArgumentException>(() => first.DrawSurface(foreignTile, new(0, 0, TileSide, TileSide), smooth: false)))
        {
            return "The pass did not report its size or took a foreign surface.";
        }

        // A fill with no clear before it loads what the frame holds, which starts as nothing.
        first.FillRect(new(0, 0, TileSide, TileSide), Red);
        first.Dispose();
        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        if (!ReferenceEquals(gpu.BeginFrame(), first))
        {
            return "A new pass was made for the second frame.";
        }

        return pixels[RedOffset] == Full && pixels[AlphaOffset] == Full ? string.Empty : "The fill did not reach the frame.";
    }

    /// <summary>Checks that a clear after drawing fills the frame.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string ClearAfterDrawing(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        using (var pass = gpu.BeginFrame())
        {
            pass.FillRect(new(0, 0, TileSide, TileSide), Red);
            pass.Clear(Green);
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        return pixels[GreenOffset] == Full && pixels[RedOffset] == 0 ? string.Empty : "The clear did not fill the frame.";
    }

    /// <summary>Checks a frame with more vertices than the first buffer holds, then a frame that releases the tile of the one before.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string LargeFrame(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        var tile = gpu.Surfaces.Create(TileSide, TileSide);
        _ = tile.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(Full);
            return true;
        });
        using (var pass = gpu.BeginFrame())
        {
            pass.Clear(Green);
            for (var i = 0; i < ManyFills; i++)
            {
                pass.FillRect(new(i % Side, 0, 1, 1), Red);
            }

            pass.DrawSurface(tile, new(0, HalfSide, TileSide, TileSide), smooth: true);
            pass.FillRect(new(0, 0, Side, Side), Blue);
        }

        tile.Dispose();
        using (var pass = gpu.BeginFrame())
        {
            pass.Clear(Green);
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        return pixels[GreenOffset] == Full ? string.Empty : "The frame after the large one was not cleared.";
    }

    /// <summary>Draws many frames back to back, rewriting a tile and changing the vertex count each time, and checks the last frame.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string FramesInFlight(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        using var tile = gpu.Surfaces.Create(TileSide, TileSide);
        var shade = FirstShade;
        for (var frame = 0; frame < InFlightFrames; frame++)
        {
            shade = (byte)(FirstShade + (frame * ShadeStep));
            _ = tile.Write(shade, static (target, in value) =>
            {
                target.Pixels.Fill(value);
                return true;
            });
            using var pass = gpu.BeginFrame();
            pass.Clear(0);

            // Every other frame has more vertices than the first buffer holds, so each slot grows while earlier frames may still run.
            var fills = frame % Alternate == 0 ? 1 : ManyFills;
            for (var fill = 0; fill < fills; fill++)
            {
                pass.FillRect(new(fill % Side, 0, 1, 1), Red);
            }

            pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        return Math.Abs(pixels[MiddlePixel] - shade) <= Rounding && Math.Abs(pixels[MiddlePixel + RedOffset] - shade) <= Rounding
            ? string.Empty
            : "The last frame did not show the last tile.";
    }

    /// <summary>Draws a tile into a frame, disposes the tile, and presents the frame.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string TileDisposedBeforePresent(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        var tile = gpu.Surfaces.Create(TileSide, TileSide);
        _ = tile.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(Full);
            return true;
        });
        using (var pass = gpu.BeginFrame())
        {
            pass.Clear(Green);
            pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
            tile.Dispose();
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        return pixels[GreenOffset] == Full && pixels[RedOffset] == 0 ? string.Empty : "A disposed tile was drawn.";
    }

    /// <summary>Checks that a clip limits drawing and that a faded fill is drawn.</summary>
    /// <param name="gpu">The backend.</param>
    /// <returns>An empty string, or what failed.</returns>
    private static string Clip(MetalRenderBackend gpu)
    {
        gpu.Resize(new(Side, Side));
        using (var pass = gpu.BeginFrame())
        {
            pass.Clear(Green);
            pass.SetClip(new(ClipStart, ClipStart, ClipSide, ClipSide));
            pass.FillRect(new(0, 0, Side, Side), Red);
            pass.ClearClip();
            pass.SetOpacity(HalfOpacity);
            pass.FillRect(new(HalfSide, HalfSide, 1, 1), Blue);
            pass.SetOpacity(1);
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        gpu.ReadPixels(pixels);
        return pixels[InsideClip + RedOffset] == Full && pixels[OutsideClip + GreenOffset] == Full ? string.Empty : "The clip did not limit the fill.";
    }

    /// <summary>Draws frames into a CAMetalLayer that is in no window.</summary>
    /// <returns>An empty string when it worked, what went wrong otherwise, or <see langword="null"/> when the machine has no GPU Metal can use.</returns>
    private static string? DrawIntoLayer()
    {
        using var layer = new CAMetalLayer();
        using var gpu = Start(layer);
        if (gpu is null)
        {
            return null;
        }

        gpu.Resize(new(Side, Side));
        DrawTile(gpu);
        gpu.Resize(new(LargeSide, LargeSide));
        DrawTile(gpu);
        return Refuses<InvalidOperationException>(() => gpu.ReadPixels(new byte[LargeSide * LargeSide * BytesPerPixel])) ? string.Empty : "A layer backend was read back.";
    }

    /// <summary>Draws a tile and a fill on a backend.</summary>
    /// <param name="gpu">The backend.</param>
    private static void DrawTile(MetalRenderBackend gpu)
    {
        using var tile = gpu.Surfaces.Create(TileSide, TileSide);
        _ = tile.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(Full);
            return true;
        });
        using var pass = gpu.BeginFrame();
        pass.Clear(Green);
        pass.DrawSurface(tile, new(0, 0, TileSide, TileSide), smooth: false);
        pass.FillRect(new(TileSide, TileSide, TileSide, TileSide), Red);
    }

    /// <summary>Tells whether a call is refused with an exception.</summary>
    /// <typeparam name="TException">The exception that counts as a refusal.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it threw <typeparamref name="TException"/>.</returns>
    private static bool Refuses<TException>(Action call)
        where TException : Exception
    {
        try
        {
            call();
        }
        catch (TException)
        {
            return true;
        }

        return false;
    }

    /// <summary>Draws a parity frame with Metal and reads it back.</summary>
    /// <param name="draw">Draws the frame.</param>
    /// <returns>The pixels, or <see langword="null"/> when the machine has no GPU Metal can use.</returns>
    private static byte[]? DrawOnMetal(Action<IRenderBackend> draw)
    {
        MetalRenderBackend gpu;
        try
        {
            gpu = new();
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        using (gpu)
        {
            var pixels = new byte[BackendParityFrame.FrameSize * BackendParityFrame.FrameSize * BackendParityFrame.BytesPerPixel];
            gpu.Resize(new(BackendParityFrame.FrameSize, BackendParityFrame.FrameSize));
            draw(gpu);
            gpu.ReadPixels(pixels);
            return pixels;
        }
    }
}
