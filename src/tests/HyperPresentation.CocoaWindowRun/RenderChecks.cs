// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Draws frames on the window's backend, so each frame reaches the window's layer: as a Metal drawable, or as the contents of a plain layer.</summary>
[SupportedOSPlatform("macos")]
internal static class RenderChecks
{
    /// <summary>The colour the frame is cleared to.</summary>
    private const uint Background = 0xFF204060;

    /// <summary>The colour of the fill.</summary>
    private const uint FillColor = 0xFFFF0000;

    /// <summary>The colour of the tile's pixels, a half transparent grey.</summary>
    private const byte TileByte = 0x7F;

    /// <summary>The side of the tile in pixels.</summary>
    private const int TileSide = 8;

    /// <summary>The side of the fill in points.</summary>
    private const double FillSide = 40;

    /// <summary>How much the faded fill counts.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Where the fill starts, in points.</summary>
    private const double FillOffset = 20;

    /// <summary>Every this many frames the tile is drawn smoothed.</summary>
    private const int SmoothEvery = 2;

    /// <summary>How long a pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 50;

    /// <summary>How many frames are drawn, so a tile is drawn, retired and replaced.</summary>
    private const int Frames = 3;

    /// <summary>Runs the drawing step.</summary>
    /// <param name="report">Receives the step's line.</param>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when every frame was drawn.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window) => CheckReport.Step(report, "frames", window, Draw);

    /// <summary>Draws several frames, each with a tile that is disposed after it, so the backend releases the tile's texture on the next frame.</summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when the backend stayed alive.</returns>
    private static bool Draw(CocoaWindow window)
    {
        var backend = window.Backend;
        for (var frame = 0; frame < Frames; frame++)
        {
            var tile = backend.Surfaces.Create(TileSide, TileSide);
            _ = tile.Write(0, static (target, in _) => Fill(target));
            using (var pass = backend.BeginFrame())
            {
                pass.Clear(Background);
                pass.DrawSurface(tile, new(0, 0, TileSide, TileSide), smooth: frame % SmoothEvery == 0);
                pass.SetClip(new(0, 0, FillSide, FillSide));
                pass.SetOpacity(HalfOpacity);
                pass.FillRect(new(FillOffset, FillOffset, FillSide, FillSide), FillColor);
                pass.SetOpacity(1);
                pass.ClearClip();

                // A clear after other drawing becomes a fill of the whole frame.
                pass.Clear(Background);
            }

            tile.Dispose();
            window.PumpEvents(PumpMilliseconds);
        }

        return backend.IsAlive;
    }

    /// <summary>Fills a tile with one grey.</summary>
    /// <param name="target">The tile's pixels.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool Fill(HyperPresentation.Core.Rendering.RenderTarget target)
    {
        target.Pixels.Fill(TileByte);
        return true;
    }
}
