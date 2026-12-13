// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;

namespace HyperPresentation.Controls.Elements;

/// <summary>A framed group of controls under a heading, laid out top to bottom, as a KDE group box.</summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("Group {Name}: {Title}")]
public sealed partial class Group
{
    /// <summary>Gets or sets the heading over the frame; empty for none.</summary>
    [DisplayText]
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;
}
