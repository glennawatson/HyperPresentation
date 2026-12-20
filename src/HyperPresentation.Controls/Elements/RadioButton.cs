// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>One of a set of options of which one is chosen: the radio buttons of the same panel and group name.</summary>
[DebuggerDisplay("RadioButton {Name}: {Text} {IsChecked}")]
public sealed partial class RadioButton : IGenerated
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

    /// <summary>Gets or sets the name of the set the option belongs to among the radio buttons of its panel; empty is a set too.</summary>
    public string GroupName
    {
        get;
        set => SetValue(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the option is chosen. Setting it from code signals nothing.</summary>
    public bool IsChecked
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the changes the user makes, with the new value; an option the user's choice turns off signals false.</summary>
    public IObservable<bool> IsCheckedChanged => _checkedChanged;

    /// <summary>Chooses the option, as the user would, turning the others of its set off and signalling every change.</summary>
    public void Choose()
    {
        if (!IsEnabled || IsChecked)
        {
            return;
        }

        if (Parent is IPanel panel)
        {
            ClearSiblings(panel);
        }

        IsChecked = true;
        _checkedChanged.OnNext(true);
        (Parent as RadioGroup)?.Chosen(this);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _checkedChanged.CompleteAndDispose();

    /// <summary>Turns off the other chosen options of the same set.</summary>
    /// <param name="panel">The panel that holds the set.</param>
    private void ClearSiblings(IPanel panel)
    {
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is not RadioButton { IsChecked: true } other || other == this || !string.Equals(other.GroupName, GroupName, StringComparison.Ordinal))
            {
                continue;
            }

            other.IsChecked = false;
            other._checkedChanged.OnNext(false);
        }
    }
}
