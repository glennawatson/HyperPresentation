// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A plain shape to decorate a layout: a rectangle, a rounded rectangle, an ellipse or a line. Rectangles are drawn from the cached
/// corners every box uses; an ellipse or a line is drawn once for its size and colours and shown every frame after. A shape with no
/// description is decoration that screen readers skip; give it one when the shape carries meaning.
/// </summary>
[DebuggerDisplay("Shape {Name}: {Kind}")]
public sealed partial class Shape : IGenerated
{
    /// <summary>The outline thickness unless told otherwise, in device pixels.</summary>
    private const double DefaultStrokeWidth = 1;

    /// <summary>Gets or sets what the shape draws.</summary>
    public ShapeKind Kind
    {
        get;
        set => Changed(SetPaint(ref field, value));
    }

    /// <summary>Gets or sets the inside colour as 0xAARRGGBB: 0 for the look's accent, and any colour with no alpha for no fill.</summary>
    public uint Fill
    {
        get;
        set => Changed(SetPaint(ref field, value));
    }

    /// <summary>Gets or sets the outline colour as 0xAARRGGBB: 0 for the look's outline, and any colour with no alpha for no outline.</summary>
    public uint Stroke
    {
        get;
        set => Changed(SetPaint(ref field, value));
    }

    /// <summary>Gets or sets the outline thickness in device pixels; 0 or less draws no outline, and a line is drawn at least one pixel thick.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double StrokeWidth
    {
        get;
        set => Changed(SetPaint(ref field, double.IsFinite(value) ? Math.Max(value, 0) : DefaultStrokeWidth));
    } = DefaultStrokeWidth;

    /// <summary>Gets or sets the corner radius of a rounded rectangle in device pixels, or NaN for the look's.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double CornerRadius
    {
        get;
        set => Changed(SetPaint(ref field, double.IsNaN(value) ? value : Math.Max(value, 0)));
    } = double.NaN;

    /// <summary>Gets or sets what the shape means, for screen readers; empty marks it as decoration.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Description
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets a number that changes whenever anything the picture is drawn from changes.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the picture of an ellipse or a line.</summary>
    public RasterSlot Raster { get; } = new();

    /// <summary>Lets the picture go once the element is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => Raster.Dispose();

    /// <summary>Marks the picture out of date when a setting changed.</summary>
    /// <param name="changed">Whether a setting changed.</param>
    private void Changed(bool changed)
    {
        if (changed)
        {
            Version++;
        }
    }
}
