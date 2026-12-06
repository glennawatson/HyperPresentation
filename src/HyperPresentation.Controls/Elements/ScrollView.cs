// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A column of controls taller than the room it is given, scrolled with the wheel, the scroll bar or by moving the keyboard to
/// a control out of view. Give it a height, or a grow share in a column, so it has less room than its content.
/// </summary>
[DebuggerDisplay("ScrollView {Name}: {Children.Count} children")]
public sealed class ScrollView : Panel
{
    /// <summary>Initializes a new instance of the <see cref="ScrollView"/> class.</summary>
    public ScrollView()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets how far the content is scrolled up, in device pixels.</summary>
    internal double Scroll { get; set; }

    /// <summary>Gets or sets the height of the content, as last laid out.</summary>
    internal double Extent { get; set; }

    /// <summary>Gets or sets how far the content is scrolled across.</summary>
    internal double ScrollAcross { get; set; }

    /// <summary>Gets or sets the content's width.</summary>
    internal double ExtentAcross { get; set; }
}
