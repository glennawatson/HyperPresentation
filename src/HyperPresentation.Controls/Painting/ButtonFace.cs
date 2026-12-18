// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Painting;

/// <summary>The picture a control shows before its label: an icon from the window's icon sets when it has one, else a built-in glyph.</summary>
/// <param name="Glyph">The built-in glyph, shown when there is no icon.</param>
/// <param name="Image">The icon, or <see langword="null"/> for none.</param>
[DebuggerDisplay("ButtonFace: {Glyph}")]
public readonly record struct ButtonFace(GlyphKind Glyph, IconImage? Image)
{
    /// <summary>Gets a value indicating whether there is nothing to show.</summary>
    public bool IsEmpty => Glyph == GlyphKind.None && Image is null;

    /// <summary>Gets the face of a control: the icon of a name in the window's icon sets, or else the glyph.</summary>
    /// <param name="look">The look, which carries the icon sets.</param>
    /// <param name="iconName">The icon's name, or empty.</param>
    /// <param name="glyph">The glyph shown when no set has the icon.</param>
    /// <returns>The face.</returns>
    public static ButtonFace Of(ControlLook look, string iconName, GlyphKind glyph) => new(glyph, IconPainter.Find(look, iconName));
}
