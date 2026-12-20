// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>An option that is on or off.</summary>
[DebuggerDisplay("CheckBox {Name}: {Text} {IsChecked}")]
public sealed partial class CheckBox : IGenerated
{
    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<bool> _checkedChanged = new();

    /// <summary>Gets or sets the label.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the option is on. Setting it from code signals nothing.</summary>
    public bool IsChecked
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the box shows a mixed state, as one that sums up several options does when only some
    /// are on. Only code sets it; the user's next click turns it on.
    /// </summary>
    public bool IsIndeterminate
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the changes the user makes, with the new value. Changes made from code are not signalled, so a binding never echoes.</summary>
    public IObservable<bool> IsCheckedChanged => _checkedChanged;

    /// <summary>Turns the option over, as the user would, and signals the change.</summary>
    public void Toggle()
    {
        if (!IsEnabled)
        {
            return;
        }

        IsChecked = IsIndeterminate || !IsChecked;
        IsIndeterminate = false;
        _checkedChanged.OnNext(IsChecked);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _checkedChanged.CompleteAndDispose();
}
