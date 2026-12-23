// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.BrowserRun;

/// <summary>Shows a frame the managed CPU backend drew on a 2D canvas of the page, and reads the canvas back.</summary>
internal static class CpuChecks
{
    /// <summary>The id of the canvas.</summary>
    private const string Canvas = "cpu";

    /// <summary>The side of the canvas in CSS pixels.</summary>
    private const int Side = 16;

    /// <summary>The side of the blue corner in pixels.</summary>
    private const int Corner = 4;

    /// <summary>Opaque red as 0xAARRGGBB, which the frame is cleared to.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Opaque blue as 0xAARRGGBB, which the corner is filled with.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>Opaque red as the page reads a pixel, 0xRRGGBBAA.</summary>
    private const int PageRed = unchecked((int)0xFF0000FF);

    /// <summary>Opaque blue as the page reads a pixel, 0xRRGGBBAA.</summary>
    private const int PageBlue = 0x0000FFFF;

    /// <summary>Draws a red frame with a blue corner on the CPU, and finds both colours on the canvas the right way round.</summary>
    /// <returns>A completed task.</returns>
    internal static Task PresentsAsync()
    {
        PageMethods.AddCanvas(Canvas, Side, Side);
        using var canvas = PageCanvas.Attach(Canvas);
        var choice = BrowserBackends.Choose(canvas, RenderBackendPreference.Cpu);
        using var backend = (CpuRenderBackend)choice.Backend;
        var size = canvas.Measure().Size;
        backend.Resize(size);
        using (var pass = backend.BeginFrame())
        {
            pass.Clear(Red);
            pass.FillRect(new(0, 0, Corner, Corner), Blue);
        }

        Expect.That(!choice.FellBack, "Asking for the CPU is not a fall back.");
        var far = PageMethods.PixelOf(Canvas, size.Width - 1, size.Height - 1);
        Expect.That(far == PageRed, $"The frame's red should reach the canvas, but its far corner is {far:X8}.");
        var near = PageMethods.PixelOf(Canvas, 1, 1);
        Expect.That(near == PageBlue, $"The frame's blue corner should reach the canvas, but it is {near:X8}.");
        return Task.CompletedTask;
    }
}
