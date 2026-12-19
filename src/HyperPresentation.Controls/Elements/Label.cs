// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>Plain text.</summary>
[DebuggerDisplay("Label {Name}: {Text}")]
public sealed partial class Label : IGenerated
{
    /// <summary>Gets or sets the text.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets the longest text the label will show, to keep its width from changing as the text does, such as the widest time of a
    /// clock. The label is as wide as this text with every digit as wide as the widest digit of the font, or as its own text when that is wider.
    /// </summary>
    public string WidthTemplate
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the text breaks onto more lines to fit the width, and at its own line ends. The text is
    /// shown as it is, so a name or a message from outside the app is safe in it; use a <see cref="RichLabel"/> for text with marks.
    /// </summary>
    public bool Wraps
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets the most characters a line of a label that wraps may hold, which keeps lines easy to follow in a wide window; 0 for the whole width.</summary>
    [Range(0, int.MaxValue)]
    public int MaxLineChars
    {
        get;
        set => SetLayout(ref field, Math.Max(0, value));
    }

    /// <summary>Gets or sets the kind of text: body, heading or hint.</summary>
    public LabelKind Kind
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the lines a label that wraps was last broken into.</summary>
    internal WrapCache Wrapping => field ??= new();
}
