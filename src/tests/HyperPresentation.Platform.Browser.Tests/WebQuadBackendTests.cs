// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks what the browser backend asks of its device for a frame: textures made and filled once, runs in order, clips, the layer, and nothing once lost.</summary>
public sealed class WebQuadBackendTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 64;

    /// <summary>The frame's height.</summary>
    private const int Height = 48;

    /// <summary>The side of a tile.</summary>
    private const int Tile = 8;

    /// <summary>The side of a filled square.</summary>
    private const int Square = 16;

    /// <summary>The colour the frame is cleared to.</summary>
    private const uint Background = 0xFF112233;

    /// <summary>The colour of a fill.</summary>
    private const uint Fill = 0xFFFF0000;

    /// <summary>The opacity of a faded layer.</summary>
    private const double Faded = 0.5;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>What separates the calls in an expected log.</summary>
    private const string Then = " | ";

    /// <summary>The frame's size.</summary>
    private static readonly SurfaceSize FrameSize = new(Width, Height);

    /// <summary>Verifies that a frame makes and fills a tile's texture, then clears and draws the runs in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_UploadsThenDrawsRunsInOrder()
    {
        var device = new RecordingQuadDevice();
        using var backend = Open(device);
        using var tile = backend.Surfaces.Create(Tile, Tile);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Background);
            pass.FillRect(new(0, 0, Square, Square), Fill);
            pass.DrawSurface(tile, new(Square, Square, Tile, Tile), smooth: true);
        }

        await Assert.That(Log(device)).IsEqualTo(
            "resize 64 48 | create 1 8 8 | upload 1 8 8 32 256 | begin 12 | clear FF112233 | draw 0 sharp 0 6 | draw 1 smooth 6 6 | end");
        await Assert.That(backend.Kind).IsEqualTo(RenderBackendKind.WebGl);
        await Assert.That(backend.IsAlive).IsTrue();
        await Assert.That(backend.Size).IsEqualTo(FrameSize);
        await Assert.That(backend.Quads.Batches.Length).IsGreaterThan(0);
        await Assert.That(((WebTileSurface)tile).Texture).IsEqualTo(1);
    }

    /// <summary>Verifies that a tile is filled again only after its pixels change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_UploadsATileOnlyWhenItChanged()
    {
        var device = new RecordingQuadDevice();
        using var backend = Open(device);
        using var tile = backend.Surfaces.Create(Tile, Tile);
        Draw(backend, tile);
        device.Calls.Clear();

        Draw(backend, tile);
        var unchanged = Log(device);
        device.Calls.Clear();
        _ = tile.Write(0, static (RenderTarget _, in int _) => true);
        Draw(backend, tile);

        await Assert.That(unchanged).IsEqualTo("begin 6 | draw 1 sharp 0 6 | end");
        await Assert.That(Log(device)).IsEqualTo("upload 1 8 8 32 256 | begin 6 | draw 1 sharp 0 6 | end");
    }

    /// <summary>Verifies that a clip is set for the runs inside it and lifted for the runs after.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_SetsAndLiftsTheClip()
    {
        var device = new RecordingQuadDevice();
        using var backend = Open(device);
        using (var pass = backend.BeginFrame())
        {
            pass.SetClip(new(Tile, Tile, Square, Square));
            pass.FillRect(new(0, 0, Width, Height), Fill);
            pass.ClearClip();
            pass.FillRect(new(0, 0, Tile, Tile), Fill);
        }

        await Assert.That(Log(device)).IsEqualTo("resize 64 48 | begin 12 | clip 8 8 16 16 | draw 0 sharp 0 6 | clip none | draw 0 sharp 6 6 | end");
    }

    /// <summary>Verifies that a faded layer is drawn apart and then shown over the frame as one quad.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_DrawsALayerApartThenOverTheFrame()
    {
        var device = new RecordingQuadDevice();
        using var backend = Open(device);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Background);
            pass.SetOpacity(Faded);
            pass.FillRect(new(0, 0, Square, Square), Fill);
        }

        await Assert.That(Log(device)).IsEqualTo(
            "resize 64 48 | begin 12 | clear FF112233 | layer begin | draw 0 sharp 0 6 | layer end | draw -1 sharp 6 6 | end");
    }

    /// <summary>Verifies that a disposed tile's texture is released at the next frame, and that its run is skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_ReleasesAndSkipsADisposedTile()
    {
        var device = new RecordingQuadDevice();
        using var backend = Open(device);
        var tile = backend.Surfaces.Create(Tile, Tile);
        Draw(backend, tile);
        device.Calls.Clear();

        using (var pass = backend.BeginFrame())
        {
            pass.DrawSurface(tile, new(0, 0, Tile, Tile), smooth: false);
            tile.Dispose();
        }

        await Assert.That(Log(device)).IsEqualTo("delete 1 | begin 6 | end");
        await Assert.That(((WebTileSurface)tile).IsDisposed).IsTrue();
        await Assert.That(((WebTileSurface)tile).Texture).IsEqualTo(QuadTextures.White);
    }

    /// <summary>Verifies that a tile another backend drew gets a texture of this backend's own, and the other's is retired to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frame_GivesATileOfAnotherBackendItsOwnTexture()
    {
        var first = new RecordingQuadDevice();
        var second = new RecordingQuadDevice();
        using var one = Open(first);
        using var two = Open(second);
        using var tile = one.Surfaces.Create(Tile, Tile);
        Draw(one, tile);
        Draw(two, tile);
        first.Calls.Clear();

        using (var pass = one.BeginFrame())
        {
            pass.Clear(Background);
        }

        await Assert.That(Log(second)).Contains("create 1 8 8 | upload 1 8 8 32 256");
        await Assert.That(Log(first)).IsEqualTo("delete 1 | begin 0 | clear FF112233 | end");
    }

    /// <summary>Verifies that a lost device is reported, takes no calls, and still hands out a pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LostDevice_DropsFramesAndResizes()
    {
        var device = new RecordingQuadDevice { IsLost = true };
        using var backend = new WebQuadBackend(device);
        backend.Resize(new(Width, Height));
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Background);
        }

        var frame = new byte[Width * Height * BytesPerPixel];

        await Assert.That(backend.IsAlive).IsFalse();
        await Assert.That(device.Calls).IsEmpty();
        await Assert.That(() => backend.ReadPixels(frame)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a frame with no size, and a resize to the size it has, ask nothing of the device.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyOrSameSize_AsksNothing()
    {
        var device = new RecordingQuadDevice();
        using var backend = new WebQuadBackend(device);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Background);
        }

        backend.Resize(new(0, Height));
        var empty = Log(device);
        backend.Resize(new(Width, Height));
        backend.Resize(new(Width, Height));
        backend.Resize(default);

        await Assert.That(empty).IsEqualTo(string.Empty);
        await Assert.That(Log(device)).IsEqualTo("resize 64 48");
        await Assert.That(backend.Size.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that the frame is read back whole, and that a buffer too small for it is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPixels_ReadsTheWholeFrame()
    {
        const byte value = 7;
        var device = new RecordingQuadDevice { ReadBack = value };
        using var backend = Open(device);
        var frame = new byte[(Width * Height * BytesPerPixel) + 1];
        backend.ReadPixels(frame);

        await Assert.That(frame[0]).IsEqualTo(value);
        await Assert.That(frame[(Width * Height * BytesPerPixel) - 1]).IsEqualTo(value);
        await Assert.That(frame[^1]).IsEqualTo((byte)0);
        await Assert.That(() => backend.ReadPixels(new byte[1])).Throws<ArgumentException>();
    }

    /// <summary>Verifies that the frame is read only after the device says it has settled, and that a cancelled wait reads nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPixelsAsync_WaitsForTheFrameToSettle()
    {
        var device = new RecordingQuadDevice { ReadBack = byte.MaxValue };
        using var backend = Open(device);
        var frame = new byte[Width * Height * BytesPerPixel];
        device.Calls.Clear();
        await backend.ReadPixelsAsync(frame, CancellationToken.None);
        var read = Log(device);
        device.Calls.Clear();

        await Assert.That(read).IsEqualTo("settle | read 12288");
        await Assert.That(frame[0]).IsEqualTo(byte.MaxValue);
        await Assert.That(async () => await backend.ReadPixelsAsync(frame, new(canceled: true))).Throws<TaskCanceledException>();
        await Assert.That(Log(device)).IsEqualTo("settle");
    }

    /// <summary>Verifies that a surface that is not this backend's tile is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawSurface_RefusesAForeignSurface()
    {
        using var backend = Open(new());
        using var foreign = new CpuPixelSurface(Tile, Tile);
        using var pass = backend.BeginFrame();

        await Assert.That(() => pass.DrawSurface(foreign, new(0, 0, Tile, Tile), smooth: false)).Throws<ArgumentException>();
        await Assert.That(pass.Size).IsEqualTo(FrameSize);
    }

    /// <summary>Verifies that disposing releases the device once and that the backend then refuses work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ReleasesTheDeviceOnce()
    {
        var device = new RecordingQuadDevice();
        var backend = Open(device);
        var pass = backend.BeginFrame();
        backend.Dispose();
        backend.Dispose();
        pass.Dispose();

        await Assert.That(device.IsDisposed).IsTrue();
        await Assert.That(backend.IsAlive).IsFalse();
        await Assert.That(Log(device)).IsEqualTo("resize 64 48");
        await Assert.That(backend.BeginFrame).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.Resize(new(Tile, Tile))).Throws<ObjectDisposedException>();
        await Assert.That(() => backend.ReadPixels(new byte[1])).Throws<ObjectDisposedException>();
        await Assert.That(async () => await backend.ReadPixelsAsync(new byte[1], CancellationToken.None)).Throws<ObjectDisposedException>();
        await Assert.That(static () => new WebQuadBackend(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Makes a backend of the frame's size on a device.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The backend.</returns>
    private static WebQuadBackend Open(RecordingQuadDevice device)
    {
        var backend = new WebQuadBackend(device);
        backend.Resize(new(Width, Height));
        return backend;
    }

    /// <summary>Draws a frame that shows one tile.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="tile">The tile.</param>
    private static void Draw(WebQuadBackend backend, IRenderSurface tile)
    {
        using var pass = backend.BeginFrame();
        pass.DrawSurface(tile, new(0, 0, Tile, Tile), smooth: false);
    }

    /// <summary>Writes a device's calls as one line.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The calls in order.</returns>
    private static string Log(RecordingQuadDevice device) => string.Join(Then, device.Calls);
}
