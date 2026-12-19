// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Moves the boxes of a canvas's own parts to the screen.</summary>
internal static class CanvasAccessibleBounds
{
    /// <summary>Moves local pixels into the window and clips them to the canvas viewport.</summary>
    /// <param name="viewport">The canvas viewport.</param>
    /// <param name="local">The local bounds.</param>
    /// <returns>The visible bounds in window coordinates.</returns>
    internal static AccessibleBounds TranslateBounds(in LayoutRect viewport, in AccessibleBounds local)
    {
        var translated = new LayoutRect(viewport.X + local.X, viewport.Y + local.Y, local.Width, local.Height);
        var clipped = viewport.Intersect(translated);
        return new((int)Math.Round(clipped.X), (int)Math.Round(clipped.Y), (int)Math.Round(clipped.Width), (int)Math.Round(clipped.Height));
    }
}
