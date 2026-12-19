// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>The play triangle or the pause bars on a <see cref="MediaBar"/>'s button, drawn from filled rows so nothing is allocated.</summary>
[DebuggerDisplay("MediaGlyph {IsPause}")]
public sealed class MediaGlyph : IToolIcon
{
    /// <summary>The share of the icon's square left empty on each side.</summary>
    private const double Margin = 0.2;

    /// <summary>Initializes a new instance of the <see cref="MediaGlyph"/> class.</summary>
    /// <param name="isPause">Whether to draw the pause bars rather than the play triangle.</param>
    public MediaGlyph(bool isPause) => IsPause = isPause;

    /// <summary>Gets a value indicating whether the glyph is the pause bars.</summary>
    public bool IsPause { get; }

    /// <inheritdoc/>
    void IToolIcon.Paint(IFramePass pass, in LayoutRect bounds, uint foreground)
    {
        var inset = Math.Round(Math.Min(bounds.Width, bounds.Height) * Margin);
        var area = new LayoutRect(bounds.X + inset, bounds.Y + inset, Math.Max(0, bounds.Width - inset - inset), Math.Max(0, bounds.Height - inset - inset));

        // Bars and rows are at least a pixel wide, so a box with no room would still be marked, beside it.
        if (!(area.Width > 0 && area.Height > 0))
        {
            return;
        }

        if (IsPause)
        {
            MediaGlyphShapes.DrawBars(pass, area, foreground);
        }
        else
        {
            MediaGlyphShapes.DrawTriangle(pass, area, foreground);
        }
    }
}
