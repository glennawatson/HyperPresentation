// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A box the user draws in with a mouse, pen or finger, such as a pad for a handwritten signature. Each stroke from a press to
/// its release is kept and signalled. The strokes are only drawn, never read, so a layout should offer another way to give the
/// same answer, such as typing a name.
/// </summary>
[DebuggerDisplay("InkPad {Name}: {Strokes.Count} strokes")]
public sealed partial class InkPad : IGenerated
{
    /// <summary>The thinnest ink, in device pixels.</summary>
    private const double ThinnestInk = 1;

    /// <summary>The thickest ink, in device pixels.</summary>
    private const double ThickestInk = 32;

    /// <summary>The ink width unless told otherwise, in device pixels.</summary>
    private const double DefaultInk = 3;

    /// <summary>Signals each stroke the user finishes.</summary>
    private readonly Signal<InkStroke> _strokeDrawn = new();

    /// <summary>The points of the stroke being drawn.</summary>
    private readonly List<Vector2> _drawing = [];

    /// <summary>Gets or sets the strokes shown, oldest first. Setting them from code signals nothing, so a binding never echoes.</summary>
    public IReadOnlyList<InkStroke> Strokes
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? []))
            {
                InkVersion++;
            }
        }
    } = [];

    /// <summary>Gets or sets what the pad is for, for screen readers, such as "Draw your signature".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the width of the ink in device pixels, from 1 to 32.</summary>
    [Range(ThinnestInk, ThickestInk)]
    public double InkWidth
    {
        get;
        set
        {
            if (SetPaint(ref field, Math.Clamp(double.IsNaN(value) ? DefaultInk : value, ThinnestInk, ThickestInk)))
            {
                InkVersion++;
            }
        }
    } = DefaultInk;

    /// <summary>Gets the strokes the user finishes, each as it is let go.</summary>
    public IObservable<InkStroke> StrokeDrawn => _strokeDrawn;

    /// <summary>Gets the points of the stroke being drawn, or none between strokes.</summary>
    public ReadOnlySpan<Vector2> Drawing => CollectionsMarshal.AsSpan(_drawing);

    /// <summary>Gets a number that changes whenever the ink shown changes.</summary>
    public int InkVersion { get; internal set; }

    /// <summary>Gets the surface the ink is drawn into, or <see langword="null"/> before the pad is first drawn with ink.</summary>
    public IRenderSurface? Surface { get; internal set; }

    /// <summary>Gets the ink version the surface holds.</summary>
    public int SurfaceVersion { get; internal set; } = -1;

    /// <summary>Gets the backend the surface was made for.</summary>
    public IRenderSurfaceFactory? SurfaceMaker { get; internal set; }

    /// <summary>Gets the ink colour the surface was drawn in, as 0xAARRGGBB.</summary>
    public uint SurfaceColor { get; internal set; }

    /// <summary>Gets the outline the ink is filled from, kept so drawing again makes no new path.</summary>
    public ImagePath InkPath { get; } = new();

    /// <summary>Starts a stroke as the user would, at a point from the pad's top left corner.</summary>
    /// <param name="x">The point's x, in device pixels.</param>
    /// <param name="y">The point's y, in device pixels.</param>
    public void Begin(double x, double y)
    {
        if (!IsEnabled)
        {
            return;
        }

        _drawing.Clear();
        _drawing.Add(new((float)x, (float)y));
        Drew();
    }

    /// <summary>Carries the stroke being drawn on to a point, as the user would. Nothing happens between strokes.</summary>
    /// <param name="x">The point's x, in device pixels.</param>
    /// <param name="y">The point's y, in device pixels.</param>
    public void Extend(double x, double y)
    {
        var point = new Vector2((float)x, (float)y);
        if (_drawing.Count == 0 || _drawing[^1] == point)
        {
            return;
        }

        _drawing.Add(point);
        Drew();
    }

    /// <summary>Finishes the stroke being drawn as the user would: keeps it with the others and signals it.</summary>
    public void Finish()
    {
        if (_drawing.Count == 0)
        {
            return;
        }

        var stroke = new InkStroke([.. _drawing]);
        _drawing.Clear();
        Strokes = [.. Strokes, stroke];
        _strokeDrawn.OnNext(stroke);
    }

    /// <summary>Marks the ink changed and draws the pad again.</summary>
    private void Drew()
    {
        InkVersion++;
        Invalidate(false);
    }

    /// <summary>Completes the element's change signals and lets the surface go once it is disposed.</summary>
    private void Release()
    {
        _strokeDrawn.CompleteAndDispose();
        Surface?.Dispose();
        Surface = null;
    }
}
