// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>Plain text.</summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("Label {Name}: {Text}")]
public sealed partial class Label
{
    /// <summary>Gets or sets the text.</summary>
    [DisplayText]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the kind of text: body, heading or hint.</summary>
    public LabelKind Kind
    {
        get;
        set => SetLayout(ref field, value);
    }
}
