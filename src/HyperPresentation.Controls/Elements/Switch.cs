// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>An on or off setting that applies at once, drawn as a sliding switch with its label after it.</summary>
[DebuggerDisplay("Switch {Name}: {Text} {IsOn}")]
public sealed partial class Switch : IKeyboardElement, IGenerated
{
    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<bool> _toggled = new();

    /// <summary>Gets or sets the label.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the setting is on. Setting it from code signals nothing.</summary>
    public bool IsOn
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the changes the user makes, with the new value.</summary>
    public IObservable<bool> IsOnChanged => _toggled;

    /// <summary>Turns the switch over as the user would, and signals.</summary>
    public void Toggle()
    {
        if (!IsEnabled)
        {
            return;
        }

        IsOn = !IsOn;
        _toggled.OnNext(IsOn);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _toggled.CompleteAndDispose();
}
