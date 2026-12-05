// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// A column of radio buttons that is one choice: its <see cref="SelectedIndex"/> is the chosen button's place, so a layout binds the
/// whole set to one number rather than each button to its own flag.
/// </summary>
[DebuggerDisplay("RadioGroup {Name}: {SelectedIndex}")]
public sealed class RadioGroup : Panel
{
    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Initializes a new instance of the <see cref="RadioGroup"/> class.</summary>
    public RadioGroup()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the place of the chosen radio button among the group's radio buttons, or -1. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(SelectionChanged))]
    public int SelectedIndex
    {
        get => PlaceOf(null);
        set
        {
            var place = 0;
            foreach (var child in Children)
            {
                if (child is not RadioButton radio)
                {
                    continue;
                }

                radio.IsChecked = place == value;
                place++;
            }
        }
    }

    /// <summary>Gets the choices the user makes.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Signals that the user chose one of the group's buttons.</summary>
    /// <param name="radio">The button.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Chosen(RadioButton radio) => _selectionChanged.OnNext(PlaceOf(radio));

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
    }

    /// <summary>Finds a radio button's place among the group's radio buttons, or the checked one's when none is named.</summary>
    /// <param name="radio">The button, or <see langword="null"/> for the checked one.</param>
    /// <returns>The place, or -1.</returns>
    private int PlaceOf(RadioButton? radio)
    {
        var place = 0;
        foreach (var child in Children)
        {
            if (child is not RadioButton each)
            {
                continue;
            }

            if (radio is null ? each.IsChecked : each == radio)
            {
                return place;
            }

            place++;
        }

        return -1;
    }
}
