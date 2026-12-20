// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A short word in a rounded box, such as a label on a file or a filter. A checkable tag turns on and off like a check box, and a
/// removable one shows a cross that removes it; Delete or Backspace removes it from the keyboard.
/// </summary>
[DebuggerDisplay("Tag {Name}: {Text} {IsChecked}")]
public sealed partial class Tag : IGenerated
{
    /// <summary>Gets or sets the word.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether a click turns the tag on and off.</summary>
    public bool IsCheckable
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether a checkable tag is on. Setting it from code signals nothing.</summary>
    public bool IsChecked
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the tag shows a cross that removes it.</summary>
    public bool IsRemovable
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the changes the user makes to a checkable tag, with the new value.</summary>
    public partial IObservable<bool> IsCheckedChanged { get; }

    /// <summary>Gets a signal each time the user removes the tag. The app takes it away; the tag stays until then.</summary>
    public partial IObservable<RxVoid> Removed { get; }

    /// <summary>Gets or sets a value indicating whether the pointer is over the cross.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool HoverRemove { get; set; }

    /// <summary>Turns a checkable tag over, as the user would, and signals the change.</summary>
    public void Toggle()
    {
        if (!IsEnabled || !IsCheckable)
        {
            return;
        }

        IsChecked = !IsChecked;
        _isCheckedChanged.OnNext(IsChecked);
    }

    /// <summary>Removes a removable tag, as the user would, by signalling <see cref="Removed"/>.</summary>
    public void Remove()
    {
        if (!IsEnabled || !IsRemovable)
        {
            return;
        }

        _removed.OnNext(RxVoid.Default);
    }
}
