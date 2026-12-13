// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A column of controls taller than the room it is given, scrolled with the wheel, the scroll bar or by moving the keyboard to
/// a control out of view. Give it a height, or a grow share in a column, so it has less room than its content.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("ScrollView {Name}: {Children.Count} children")]
public sealed partial class ScrollView
{
    /// <summary>Gets how far the content is scrolled up, in device pixels.</summary>
    public double Scroll { get; internal set; }

    /// <summary>Gets the height of the content, as last laid out.</summary>
    public double Extent { get; internal set; }

    /// <summary>Gets how far the content is scrolled across.</summary>
    public double ScrollAcross { get; internal set; }

    /// <summary>Gets the content's width.</summary>
    public double ExtentAcross { get; internal set; }
}
