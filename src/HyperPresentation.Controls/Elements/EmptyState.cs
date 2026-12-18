// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// What a view shows when it has nothing yet, such as no documents open: a large glyph, a title and a line of help, centred in the
/// space, so the empty space reads as calm and intended rather than broken.
/// </summary>
[DebuggerDisplay("EmptyState {Name}: {Title}")]
public sealed partial class EmptyState : IGenerated
{
    /// <summary>Gets or sets the name of an icon in the window's icon sets shown over the title in place of <see cref="Glyph"/>, which shows when no set has the icon.</summary>
    public string IconName
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the glyph over the title, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph
    {
        get;
        set => SetPaint(ref field, value);
    } = GlyphKind.None;

    /// <summary>Gets or sets the title, such as "No documents open".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the line of help under the title, such as "Drop a file here or press Ctrl+O".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Message
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;
}
