// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Two panes, its first two shown children, with a divider between them the user drags or moves with the arrow keys.
/// The panes sit side by side, or one above the other when <see cref="IsStacked"/> is set.
/// </summary>
[DebuggerDisplay("SplitView {Name}: {Position}")]
public sealed partial class SplitView : IKeyboardElement, IGenerated, IHorizontal
{
    /// <summary>Where the divider starts: halfway.</summary>
    private const double Halfway = 0.5;

    /// <summary>Signals each move the user makes.</summary>
    private readonly Signal<double> _positionChanged = new();

    /// <summary>Signals each size the user gives the fixed pane.</summary>
    private readonly Signal<double> _fixedPaneSizeChanged = new();

    /// <summary>Where the divider is, from 0 to 1.</summary>
    private double _position = Halfway;

    /// <summary>The size the fixed pane keeps, or NaN.</summary>
    private double _keptSize = double.NaN;

    /// <summary>Gets or sets a value indicating whether the panes sit one above the other rather than side by side.</summary>
    public bool IsStacked
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets where the divider is, as the share of the room the first pane takes, from 0 to 1. Setting it from code signals nothing.</summary>
    [Range(0.0, 1.0)]
    public double Position
    {
        get => _position;
        set
        {
            var next = double.IsNaN(value) ? Halfway : Math.Clamp(value, 0, 1);
            if (Math.Abs(next - _position) <= double.Epsilon)
            {
                return;
            }

            KeptSize = double.NaN;
            _ = SetLayout(ref _position, next);
        }
    }

    /// <summary>
    /// Gets or sets the pane that keeps its size as the split view grows or shrinks, as a sidebar does. The other pane takes the change,
    /// and <see cref="Position"/> follows without a signal. With <see cref="SplitPane.None"/> both panes keep their share.
    /// </summary>
    public SplitPane FixedPane
    {
        get;
        set
        {
            if (field != SplitPane.None && field != value)
            {
                // The size kept is the other pane's.
                KeptSize = double.NaN;
            }

            _ = SetLayout(ref field, value);
        }
    }

    /// <summary>
    /// Gets or sets the size of the pane <see cref="FixedPane"/> names, in units of the display scale. Bind it when several windows or tabs
    /// share one sidebar width, or to keep the width for next time. NaN takes the size from <see cref="Position"/>, and setting the position
    /// lets go of it. Setting it from code signals nothing.
    /// </summary>
    [Range(0.0, double.PositiveInfinity)]
    public double FixedPaneSize
    {
        get => _keptSize;
        set => SetLayout(ref _keptSize, value < 0 ? 0 : value);
    }

    /// <summary>Gets the moves the user makes, with the new position.</summary>
    public IObservable<double> PositionChanged => _positionChanged;

    /// <summary>Gets the sizes the user gives the fixed pane by moving the divider.</summary>
    public IObservable<double> FixedPaneSizeChanged => _fixedPaneSizeChanged;

    /// <summary>Gets or sets the divider's grab area, placed by layout.</summary>
    [System.ComponentModel.Browsable(false)]
    public Core.Layout.LayoutRect Divider { get; set; }

    /// <summary>Gets or sets the size the fixed pane keeps, in units of the display scale, or NaN to take it from the position at the next layout.</summary>
    internal double KeptSize
    {
        get => _keptSize;
        set => SetValue(ref _keptSize, value, nameof(FixedPaneSize));
    }

    /// <summary>Gets or sets the room both panes had at the last layout, in units of the display scale.</summary>
    internal double Room { get; set; }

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

        if (FixedPane != SplitPane.None && Room > 0)
        {
            KeptSize = Room * (FixedPane == SplitPane.First ? Position : 1 - Position);
            _fixedPaneSizeChanged.OnNext(KeptSize);
        }

        _positionChanged.OnNext(Position);
    }

    /// <summary>Takes the position a fixed pane's size gives, while the view is laid out.</summary>
    /// <param name="position">The position.</param>
    internal void Follow(double position) => _position = position;

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _positionChanged.CompleteAndDispose();
        _fixedPaneSizeChanged.CompleteAndDispose();
    }
}
