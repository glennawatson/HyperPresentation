// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text;

/// <summary>Places glyphs on the pixels.</summary>
internal static class GlyphPlacing
{
    /// <summary>Places a run's picture, when it has one.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="run">The run.</param>
    /// <param name="x">The left edge of the run.</param>
    /// <param name="top">The top of the line.</param>
    internal static void Place(IFramePass pass, TextRun run, double x, double top)
    {
        if (run.Surface is { } surface)
        {
            pass.DrawSurface(surface, new(Math.Round(x), Math.Round(top), run.Width, run.Height), false);
        }
    }
}
