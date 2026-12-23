// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.BrowserRun;

/// <summary>Draws frames with the real WebGL 2 device and reads them back.</summary>
internal static class DeviceChecks
{
    /// <summary>What is noted for a WebGPU check in a browser with no WebGPU.</summary>
    internal const string MissingWebGpu = "This browser gives a canvas no WebGPU device.";

    /// <summary>The frame's width in pixels.</summary>
    private const int Width = 64;

    /// <summary>The frame's height in pixels.</summary>
    private const int Height = 48;

    /// <summary>The middle of the frame across.</summary>
    private const int MiddleX = Width / 2;

    /// <summary>The middle of the frame down.</summary>
    private const int MiddleY = Height / 2;

    /// <summary>The last column of the frame.</summary>
    private const int LastX = Width - 1;

    /// <summary>The last line of the frame.</summary>
    private const int LastY = Height - 1;

    /// <summary>The side of the tile in pixels.</summary>
    private const int Tile = 8;

    /// <summary>The side of the clip in pixels.</summary>
    private const int Clip = 16;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most a channel may differ where a blend was rounded.</summary>
    private const int BlendTolerance = 2;

    /// <summary>The opacity of the faded layer.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Opaque blue as 0xAARRGGBB.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>Opaque red as 0xAARRGGBB.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Opaque green as 0xAARRGGBB.</summary>
    private const uint Green = 0xFF00FF00;

    /// <summary>Opaque white as 0xAARRGGBB.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>Opaque black as 0xAARRGGBB.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Opaque mid grey as 0xAARRGGBB, which white at half opacity over black gives.</summary>
    private const uint Grey = 0xFF808080;

    /// <summary>Runs every device check with one GPU interface. A browser with no WebGPU has those checks noted as missing, not failed.</summary>
    /// <param name="report">The report each check writes its line in.</param>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>A task that completes when the checks have run.</returns>
    internal static async Task RunAllAsync(BrowserRunReport report, RenderBackendKind kind)
    {
        var modern = kind == RenderBackendKind.WebGpu;
        (string Name, Func<RenderBackendKind, Task> Check)[] checks =
        [
            (modern ? BrowserRunChecks.WebGpuDraws : BrowserRunChecks.DeviceDraws, DrawsAsync),
            (modern ? BrowserRunChecks.WebGpuClips : BrowserRunChecks.DeviceClips, ClipsAsync),
            (modern ? BrowserRunChecks.WebGpuFades : BrowserRunChecks.DeviceFades, FadesAsync),
            (modern ? BrowserRunChecks.WebGpuRetires : BrowserRunChecks.DeviceRetires, RetiresAsync),
        ];
        var missing = await MissingOfAsync(kind);
        foreach (var (name, check) in checks)
        {
            if (missing.Length > 0)
            {
                report.Missing(name, missing);
                continue;
            }

            await report.RunAsync(name, () => check(kind));
        }
    }

    /// <summary>
    /// Says why a browser's checks of one GPU interface cannot run. A browser on a machine with no GPU may refuse WebGL 2, not
    /// every browser has WebGPU, and one may hand out a WebGPU device that its machine's driver then cannot keep. The checks then
    /// say so, with the browser's own reason where it gives one.
    /// </summary>
    /// <param name="kind">The GPU interface.</param>
    /// <returns>The reason, or empty when the browser draws a frame with the interface and gives it back.</returns>
    internal static async Task<string> MissingOfAsync(RenderBackendKind kind)
    {
        if (!Has(kind))
        {
            return kind == RenderBackendKind.WebGpu ? MissingWebGpu : $"This browser gives a canvas no WebGL 2 context: {PageMethods.WebGlRefusal()}";
        }

        try
        {
            using var backend = Open($"works-{Guid.NewGuid():N}", kind);
            using (var pass = backend.BeginFrame())
            {
                pass.Clear(Blue);
            }

            _ = await ReadAsync(backend);
            return string.Empty;
        }
        catch (Exception error) when (error is JSException or InvalidOperationException)
        {
            return $"This browser's {kind} device does not draw a frame that can be read back: {error.Message}";
        }
    }

    /// <summary>Gets whether the browser gives a canvas a context of one GPU interface.</summary>
    /// <param name="kind">The GPU interface.</param>
    /// <returns><see langword="true"/> when a device can be made.</returns>
    internal static bool Has(RenderBackendKind kind)
    {
        var id = $"has-{kind}-{Guid.NewGuid():N}";
        PageMethods.AddCanvas(id, Tile, Tile);
        using var canvas = PageCanvas.Attach(id);
        using var device = canvas.CreateGpuDevice(kind);
        return device is not null;
    }

    /// <summary>Clears, fills a quarter and draws a tile, then reads each back where it was drawn.</summary>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>A task that completes when the frame was read back.</returns>
    internal static async Task DrawsAsync(RenderBackendKind kind)
    {
        using var backend = Open("device-draws", kind);
        using var tile = GreenTile(backend);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Blue);
            pass.FillRect(new(0, 0, MiddleX, MiddleY), Red);
            pass.DrawSurface(tile, new(MiddleX, MiddleY, Tile, Tile), smooth: false);
        }

        var frame = await ReadAsync(backend);
        Expect.Pixel(frame, Width, (1, 1), Red, 1);
        Expect.Pixel(frame, Width, (MiddleX - 1, MiddleY - 1), Red, 1);
        Expect.Pixel(frame, Width, (LastX, 1), Blue, 1);
        Expect.Pixel(frame, Width, (1, LastY), Blue, 1);
        Expect.Pixel(frame, Width, (MiddleX + 1, MiddleY + 1), Green, 1);
        Expect.Pixel(frame, Width, (MiddleX + Tile - 1, MiddleY + Tile - 1), Green, 1);
        Expect.Pixel(frame, Width, (MiddleX + Tile + 1, MiddleY + Tile + 1), Blue, 1);
        Expect.That(backend.Kind == kind && backend.IsAlive, $"The backend should be a live {kind} one.");
    }

    /// <summary>Fills the whole frame inside a clip, and finds only the clip filled.</summary>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>A task that completes when the frame was read back.</returns>
    internal static async Task ClipsAsync(RenderBackendKind kind)
    {
        using var backend = Open("device-clips", kind);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Black);
            pass.SetClip(new(Tile, Tile, Clip, Clip));
            pass.FillRect(new(0, 0, Width, Height), White);
            pass.ClearClip();
            pass.FillRect(new(Width - Tile, Height - Tile, Tile, Tile), Red);
        }

        var frame = await ReadAsync(backend);
        Expect.Pixel(frame, Width, (Tile + 1, Tile + 1), White, 1);
        Expect.Pixel(frame, Width, (Tile + Clip - 1, Tile + Clip - 1), White, 1);
        Expect.Pixel(frame, Width, (Tile - 1, Tile + 1), Black, 1);
        Expect.Pixel(frame, Width, (Tile + Clip + 1, Tile + Clip + 1), Black, 1);
        Expect.Pixel(frame, Width, (LastX, LastY), Red, 1);
    }

    /// <summary>Draws white at half opacity over black as one layer, and finds mid grey with the top of the layer still at the top.</summary>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>A task that completes when the frame was read back.</returns>
    internal static async Task FadesAsync(RenderBackendKind kind)
    {
        using var backend = Open("device-fades", kind);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Black);
            pass.SetOpacity(HalfOpacity);
            pass.FillRect(new(0, 0, Width, Tile), White);
            pass.SetOpacity(1);
        }

        var frame = await ReadAsync(backend);
        Expect.Pixel(frame, Width, (1, 1), Grey, BlendTolerance);
        Expect.Pixel(frame, Width, (1, LastY), Black, 1);
    }

    /// <summary>Disposes a tile between frames and draws on, so its texture is released without the next frame failing.</summary>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>A task that completes when the frame was read back.</returns>
    internal static async Task RetiresAsync(RenderBackendKind kind)
    {
        using var backend = Open("device-retires", kind);
        var tile = GreenTile(backend);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Black);
            pass.DrawSurface(tile, new(0, 0, Tile, Tile), smooth: true);
        }

        Expect.Pixel(await ReadAsync(backend), Width, (1, 1), Green, 1);
        Expect.That(((WebTileSurface)tile).Texture != QuadTextures.White, "The tile should have a texture once it is drawn.");
        tile.Dispose();
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Blue);
        }

        Expect.Pixel(await ReadAsync(backend), Width, (1, 1), Blue, 1);
    }

    /// <summary>Adds a canvas to the page and makes the backend that draws it.</summary>
    /// <param name="name">What the canvas is for, which with the kind makes its id.</param>
    /// <param name="kind">The GPU interface the device draws with.</param>
    /// <returns>The backend, at the frame's size.</returns>
    /// <exception cref="InvalidOperationException">The browser gave the canvas no context of the kind.</exception>
    private static WebQuadBackend Open(string name, RenderBackendKind kind)
    {
        var id = $"{name}-{kind}";
        PageMethods.AddCanvas(id, Width, Height);
        using var canvas = PageCanvas.Attach(id, keepsFrame: true);
        var device = canvas.CreateGpuDevice(kind) ?? throw new InvalidOperationException($"The browser gave the canvas no {kind} context.");
        var backend = new WebQuadBackend(device);
        backend.Resize(new(Width, Height));
        return backend;
    }

    /// <summary>Makes a tile filled with opaque green.</summary>
    /// <param name="backend">The backend whose factory makes it.</param>
    /// <returns>The tile.</returns>
    private static IRenderSurface GreenTile(WebQuadBackend backend)
    {
        var tile = backend.Surfaces.Create(Tile, Tile);
        _ = tile.Write(Green, static (RenderTarget target, in uint colour) =>
        {
            // The four bytes of a BGRA pixel read as one number are the colour as 0xAARRGGBB.
            MemoryMarshal.Cast<byte, uint>(target.Pixels).Fill(colour);
            return true;
        });
        return tile;
    }

    /// <summary>Reads the frame just drawn, once the GPU has handed it over.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns>The frame as premultiplied BGRA with the top line first.</returns>
    private static async Task<byte[]> ReadAsync(WebQuadBackend backend)
    {
        var frame = new byte[Width * Height * BytesPerPixel];
        await backend.ReadPixelsAsync(frame, CancellationToken.None);
        return frame;
    }
}
