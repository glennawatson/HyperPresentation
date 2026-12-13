// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>An on or off setting that applies at once, drawn as a sliding switch with its label after it.</summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("Switch {Name}: {Text} {IsOn}")]
public sealed partial class Switch
{
    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<bool> _toggled = new();

    /// <summary>Gets or sets the label.</summary>
    [DisplayText]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the setting is on. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(Toggled))]
    public bool IsOn
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the changes the user makes, with the new value.</summary>
    public IObservable<bool> Toggled => _toggled;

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
    private void Release()
    {
        _toggled.OnCompleted();
        _toggled.Dispose();
    }
}
