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

    /// <summary>The events handled.</summary>
    private readonly List<WindowEventKind> _kinds = [];

    /// <summary>The points the events were aimed at.</summary>
    private readonly List<SheetPoint> _points = [];

    /// <summary>Gets the sheets painted over, in order.</summary>
    internal IReadOnlyList<int> Painted => _painted;

    /// <summary>Gets the kinds of the events handled, in order.</summary>
    internal IReadOnlyList<WindowEventKind> Kinds => _kinds;

    /// <summary>Gets the points the events were aimed at, in order.</summary>
    internal IReadOnlyList<SheetPoint> Points => _points;

    /// <summary>Gets or sets what handling an event reports.</summary>
    internal bool Handles { get; set; }

    /// <inheritdoc/>
    public void Paint(IFramePass pass, in SheetPlace place) => _painted.Add(place.Sheet);

    /// <inheritdoc/>
    public bool Handle(in WindowEvent windowEvent, in SheetPoint point)
    {
        _kinds.Add(windowEvent.Kind);
        _points.Add(point);
        return Handles;
    }
}
