// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// Two panes, its first two shown children, with a divider between them the user drags or moves with the arrow keys.
/// The panes sit side by side, or one above the other when <see cref="IsStacked"/> is set.
/// </summary>
[DebuggerDisplay("SplitView {Name}: {Position}")]
public sealed class SplitView : Panel
{
    /// <summary>Where the divider starts: halfway.</summary>
    private const double Halfway = 0.5;

    /// <summary>Signals each move the user makes.</summary>
    private readonly Signal<double> _positionChanged = new();

    /// <summary>Initializes a new instance of the <see cref="SplitView"/> class.</summary>
    public SplitView()
        : base(Orientation.Horizontal)
    {
    }

    /// <summary>Gets or sets a value indicating whether the panes sit one above the other rather than side by side.</summary>
    public bool IsStacked
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets where the divider is, as the share of the room the first pane takes, from 0 to 1. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(PositionChanged))]
    public double Position
    {
        get;
        set => SetLayout(ref field, double.IsNaN(value) ? Halfway : Math.Clamp(value, 0, 1));
    } = Halfway;

    /// <summary>Gets the moves the user makes, with the new position.</summary>
    public IObservable<double> PositionChanged => _positionChanged;

    /// <summary>Gets or sets the divider's grab area, placed by layout.</summary>
    internal Core.Layout.LayoutRect Divider { get; set; }

    /// <summary>Moves the divider as the user would, and signals when that moves it.</summary>
    /// <param name="position">The new position, from 0 to 1.</param>
    public void Move(double position)
    {
        if (!IsEnabled || double.IsNaN(position))
        {
            return;
        }

        var before = Position;
        Position = position;
        if (Math.Abs(Position - before) <= double.Epsilon)
        {
            return;
        }

        _positionChanged.OnNext(Position);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _positionChanged.OnCompleted();
        _positionChanged.Dispose();
    }
}
