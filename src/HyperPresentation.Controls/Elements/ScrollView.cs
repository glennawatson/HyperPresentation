// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A column of controls taller than the room it is given, scrolled with the wheel, the scroll bar or by moving the keyboard to
/// a control out of view. Give it a height, or a grow share in a column, so it has less room than its content.
/// </summary>
[DebuggerDisplay("ScrollView {Name}: {Children.Count} children")]
public sealed partial class ScrollView : IGenerated, IPanel
{
    /// <summary>Gets or sets when the scroll bars show: when the content overflows, always, or never.</summary>
    public ScrollBarVisibility BarVisibility
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets how far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ScrollStep
    {
        get;
        set => SetValue(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets the shortest the scroll bar's thumb gets, in device pixels, so it stays easy to grab; 0 for the theme's handle size.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ThumbSize
    {
        get;
        set => SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>
    /// Gets a signal of how many children there are, each time less than another view of them is left, so that more can be added before
    /// the person gets there. It tells once until the content grows or the person moves away.
    /// </summary>
    public IObservable<int> EndNeared => EndWatch.Neared;

    /// <summary>Gets or sets how far the content is scrolled up, in device pixels.</summary>
    [System.ComponentModel.Browsable(false)]
    public double Scroll
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets the height of the content, as last laid out.</summary>
    [System.ComponentModel.Browsable(false)]
    public double Extent { get; set; }

    /// <summary>Gets or sets how far the content is scrolled across.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ScrollAcross
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets the content's width.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ExtentAcross { get; set; }

    /// <summary>Gets what keeps watch for the end of the content.</summary>
    internal EndWatch EndWatch { get; } = new();

    /// <summary>Ends the signals.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void Release() => EndWatch.Dispose();
}
