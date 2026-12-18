// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window with a menu bar whose items a test gives shortcuts, and one control of each kind that may have the keyboard.</summary>
internal sealed class ShortcutWindow : IDisposable
{
    /// <summary>The root.</summary>
    private readonly Column _root = new();

    /// <summary>The menu the items are in.</summary>
    private readonly MenuItem _menu = new() { Text = "Edit" };

    /// <summary>What the items' clicks are counted into.</summary>
    private readonly MultipleDisposable _watches = [];

    /// <summary>Initializes a new instance of the <see cref="ShortcutWindow"/> class with the conventions of a desktop.</summary>
    internal ShortcutWindow()
        : this(InputConventions.Kde)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ShortcutWindow"/> class.</summary>
    /// <param name="conventions">The conventions of the platform.</param>
    internal ShortcutWindow(InputConventions conventions)
    {
        var bar = new MenuBar();
        bar.Add(_menu);
        _root.Add(bar);
        Field = new() { Text = "abc" };
        Area = new() { Kind = TextFieldKind.MultiLine, Text = "one\ntwo" };
        Search = new() { Kind = TextFieldKind.Search };
        Number = new();
        Button = new() { Text = "Go" };
        Combo = new() { Items = ["a", "b"] };
        Recorder = new();
        foreach (var element in new IElement[] { Field, Area, Search, Number, Button, Combo, Recorder })
        {
            _root.Add(element);
        }

        Driver = new(_root);
        Driver.Host.Conventions = conventions;
        Driver.Host.Clipboard = Clipboard;
    }

    /// <summary>Gets the driver.</summary>
    internal ElementDriver Driver { get; }

    /// <summary>Gets the single line field, holding "abc".</summary>
    internal TextField Field { get; }

    /// <summary>Gets the multi-line field, holding two lines.</summary>
    internal TextField Area { get; }

    /// <summary>Gets the search field, empty.</summary>
    internal TextField Search { get; }

    /// <summary>Gets the number box.</summary>
    internal NumberBox Number { get; }

    /// <summary>Gets the button.</summary>
    internal Button Button { get; }

    /// <summary>Gets the combo box.</summary>
    internal ComboBox Combo { get; }

    /// <summary>Gets the field that records shortcuts.</summary>
    internal ShortcutField Recorder { get; }

    /// <summary>Gets the clipboard of the window.</summary>
    internal MemoryClipboard Clipboard { get; } = new();

    /// <summary>Gets how many times an item of the menu was chosen.</summary>
    internal int Chosen { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _watches.Dispose();
        Driver.Dispose();
    }

    /// <summary>Adds an item with a shortcut to the menu.</summary>
    /// <param name="key">The shortcut's key.</param>
    /// <param name="held">The shortcut's modifiers.</param>
    /// <returns>The item.</returns>
    internal MenuItem Add(Key key, KeyModifiers held)
    {
        var item = new MenuItem { Text = $"{key}", ShortcutKey = key, ShortcutModifiers = held };
        _menu.Add(item);
        _watches.Add(item.Clicked.SubscribeSafe(_ => Chosen++));
        Driver.Layout();
        return item;
    }

    /// <summary>Moves the keyboard to an element.</summary>
    /// <param name="element">The element, or <see langword="null"/> for none.</param>
    internal void Focus(IElement? element) => Driver.Host.Focus(element);

    /// <summary>Presses a key and says how often the menu's items were chosen by it.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>How many items were chosen.</returns>
    internal int Press(Key key, KeyModifiers held)
    {
        var before = Chosen;
        _ = Driver.Key(key, held);
        return Chosen - before;
    }
}
