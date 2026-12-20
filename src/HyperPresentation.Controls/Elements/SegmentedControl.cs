// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A choice of one from a few, shown as a row of joined buttons, the chosen one filled.</summary>
[DebuggerDisplay("SegmentedControl {Name}: {Items.Count} items")]
public sealed partial class SegmentedControl : IKeyboardElement, IGenerated
{
    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>The chosen segment.</summary>
    private int _selectedIndex;

    /// <summary>Gets or sets the segments' text.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Items
    {
        get;
        set => SetLayout(ref field, value ?? []);
    } = [];

    /// <summary>Gets or sets the chosen segment. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetPaint(ref _selectedIndex, Math.Max(0, value));
    }

    /// <summary>Gets the choices the user makes.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets or sets the segment under the pointer, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverSegment { get; set; } = -1;

    /// <summary>Chooses a segment as the user would, signalling the choice.</summary>
    /// <param name="index">The segment.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Items.Count || !SetPaint(ref _selectedIndex, index, nameof(SelectedIndex)))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _selectionChanged.CompleteAndDispose();
}
