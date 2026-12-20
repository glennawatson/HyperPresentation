// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sheet overlay that counts what it is asked to paint, remembers the events and points it is given, and answers as the test says.</summary>
internal sealed class RecordingOverlay : ISheetOverlay
{
    /// <summary>The sheets painted over.</summary>
    private readonly List<int> _painted = [];

    /// <summary>The names of the inputs offered.</summary>
    private readonly List<string> _inputs = [];

    /// <summary>The points the events were aimed at.</summary>
    private readonly List<SheetPoint> _points = [];

    /// <summary>Gets the sheets painted over, in order.</summary>
    internal IReadOnlyList<int> Painted => _painted;

    /// <summary>Gets the names of the inputs offered, in order.</summary>
    internal IReadOnlyList<string> Inputs => _inputs;

    /// <summary>Gets the points the events were aimed at, in order.</summary>
    internal IReadOnlyList<SheetPoint> Points => _points;

    /// <summary>Gets or sets what handling an event reports.</summary>
    internal bool Handles { get; set; }

    /// <inheritdoc/>
    public void Paint(IFramePass pass, in SheetPlace place) => _painted.Add(place.Sheet);

    /// <inheritdoc/>
    public bool PointerDown(in PointerInput pointer, in SheetPoint point) => Record(nameof(PointerDown), point);

    /// <inheritdoc/>
    public bool PointerMoved(in PointerInput pointer, in SheetPoint point) => Record(nameof(PointerMoved), point);

    /// <inheritdoc/>
    public void PointerUp(in PointerInput pointer, in SheetPoint point) => _ = Record(nameof(PointerUp), point);

    /// <inheritdoc/>
    public bool KeyDown(in KeyInput key) => Record(nameof(KeyDown), default);

    /// <summary>Notes an input.</summary>
    /// <param name="input">Its name.</param>
    /// <param name="point">Where it was aimed.</param>
    /// <returns>What the test asked for.</returns>
    private bool Record(string input, in SheetPoint point)
    {
        _inputs.Add(input);
        _points.Add(point);
        return Handles;
    }
}
