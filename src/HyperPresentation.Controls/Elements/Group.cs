// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A framed group of controls under a heading, laid out top to bottom, as a KDE group box.</summary>
[DebuggerDisplay("Group {Name}: {Title}")]
public sealed class Group : Panel
{
    /// <summary>Initializes a new instance of the <see cref="Group"/> class.</summary>
    public Group()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the heading over the frame; empty for none.</summary>
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;
}
