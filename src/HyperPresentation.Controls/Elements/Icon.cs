// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Elements;

/// <summary>A glyph on its own, such as beside a heading, at the size of the interface text's icons or twice that.</summary>
[DebuggerDisplay("Icon {Name}: {Glyph}")]
public sealed class Icon : Element
{
    /// <summary>Gets or sets the glyph.</summary>
    public GlyphKind Glyph
    {
        get;
        set => SetPaint(ref field, value);
    } = GlyphKind.None;

    /// <summary>Gets or sets a value indicating whether the icon is twice the usual size.</summary>
    public bool IsLarge
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets what the icon means, for screen readers; an icon without one is passed over as decoration.</summary>
    public string Description
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // An icon signals nothing.
    }
}
