// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A column of radio buttons that is one choice: its <see cref="SelectedIndex"/> is the chosen button's place, so a layout binds the
/// whole set to one number rather than each button to its own flag.
/// </summary>
[DebuggerDisplay("RadioGroup {Name}: {SelectedIndex}")]
public sealed partial class RadioGroup : IGenerated, IPanel
{
    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Gets or sets the place of the chosen radio button among the group's radio buttons, or -1. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => PlaceOf(null);
        set
        {
            var before = SelectedIndex;
            Check(value);
            if (SelectedIndex != before)
            {
                ElementState.RaisePropertyChanged(this, nameof(SelectedIndex));
            }
        }
    }

    /// <summary>Gets the choices the user makes.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Signals that the user chose one of the group's buttons.</summary>
    /// <param name="radio">The button, one of the group's.</param>
    /// <exception cref="ArgumentException">The button is not in the group.</exception>
    public void Chosen(RadioButton radio)
    {
        ArgumentNullException.ThrowIfNull(radio);
        var place = PlaceOf(radio);
        if (place < 0)
        {
            throw new ArgumentException("The button is not in this group.", nameof(radio));
        }

        ElementState.RaisePropertyChanged(this, nameof(SelectedIndex));
        _selectionChanged.OnNext(place);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _selectionChanged.CompleteAndDispose();

    /// <summary>Checks the radio button at a place, and clears the others.</summary>
    /// <param name="checkedPlace">The place, or -1 to clear them all.</param>
    private void Check(int checkedPlace)
    {
        var place = 0;
        foreach (var child in Children)
        {
            if (child is not RadioButton radio)
            {
                continue;
            }

            radio.IsChecked = place == checkedPlace;
            place++;
        }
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
