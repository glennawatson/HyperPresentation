// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A short word in a rounded box, such as a label on a file or a filter. A checkable tag turns on and off like a check box, and a
/// removable one shows a cross that removes it; Delete or Backspace removes it from the keyboard.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("Tag {Name}: {Text} {IsChecked}")]
public sealed partial class Tag
{
    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<bool> _checkedChanged = new();

    /// <summary>Signals each time the user removes the tag.</summary>
    private readonly Signal<RxVoid> _removed = new();

    /// <summary>Gets or sets the word.</summary>
    [DisplayText]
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
    [UserChanges(nameof(CheckedChanged))]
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
    public IObservable<bool> CheckedChanged => _checkedChanged;

    /// <summary>Gets a signal each time the user removes the tag. The app takes it away; the tag stays until then.</summary>
    public IObservable<RxVoid> Removed => _removed;

    /// <summary>Gets or sets a value indicating whether the pointer is over the cross.</summary>
    internal bool HoverRemove { get; set; }

    /// <summary>Turns a checkable tag over, as the user would, and signals the change.</summary>
    public void Toggle()
    {
        if (!IsEnabled || !IsCheckable)
        {
            return;
        }

        IsChecked = !IsChecked;
        _checkedChanged.OnNext(IsChecked);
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

    /// <summary>Completes the element's signals once it is disposed.</summary>
    private void Release()
    {
        _checkedChanged.OnCompleted();
        _checkedChanged.Dispose();
        _removed.OnCompleted();
        _removed.Dispose();
    }
}
