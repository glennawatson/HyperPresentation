// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how pointer and keyboard events reach an element tree.</summary>
public sealed class ElementInputTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 600;

    /// <summary>The slider's most value.</summary>
    private const double Most = 50;

    /// <summary>The steps of one page key.</summary>
    private const double PageSteps = 10;

    /// <summary>Verifies that a press and release over a button clicks it once, and a release elsewhere does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Button_ClickCountsOnlyWhenReleasedOverIt()
    {
        using var frame = new CpuFrame(Side, Side);
        var button = new Button { Text = "Save" };
        var column = new Column();
        column.Add(button);
        using var host = Host(frame, column);
        var clicks = 0;
        using var subscription = button.Clicked.SubscribeSafe(_ => clicks++);

        Click(host, button.Bounds);
        Press(host, button.Bounds);
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, Side - 1, Side - 1, (uint)PointerButtons.Left, 0));

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies that Tab moves the keyboard in reading order, wraps, and that Shift+Tab goes back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_MovesInReadingOrderAndWraps()
    {
        using var frame = new CpuFrame(Side, Side);
        var first = new TextField();
        var label = new Label { Text = "Skipped" };
        var second = new CheckBox { Text = "Two" };
        var disabled = new Button { Text = "Off", IsEnabled = false };
        var column = new Column();
        column.Add(first);
        column.Add(label);
        column.Add(second);
        column.Add(disabled);
        using var host = Host(frame, column);

        _ = Key(host, HyperPresentation.Core.Input.Key.Tab, KeyModifiers.None);
        var afterOne = host.Focused;
        _ = Key(host, HyperPresentation.Core.Input.Key.Tab, KeyModifiers.None);
        var afterTwo = host.Focused;
        _ = Key(host, HyperPresentation.Core.Input.Key.Tab, KeyModifiers.None);
        var wrapped = host.Focused;
        _ = Key(host, HyperPresentation.Core.Input.Key.Tab, KeyModifiers.Shift);

        await Assert.That(afterOne).IsEqualTo(first);
        await Assert.That(afterTwo).IsEqualTo(second);
        await Assert.That(wrapped).IsEqualTo(first);
        await Assert.That(host.Focused).IsEqualTo(second);
        await Assert.That(host.FocusVisible).IsTrue();
    }

    /// <summary>Verifies that Space toggles a check box and signals only the user's change, not one made from code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckBox_SignalsUserChangesOnly()
    {
        using var frame = new CpuFrame(Side, Side);
        var check = new CheckBox { Text = "Dark" };
        var column = new Column();
        column.Add(check);
        using var host = Host(frame, column);
        var changes = new List<bool>();
        using var subscription = check.CheckedChanged.SubscribeSafe(changes.Add);

        check.IsChecked = true;
        host.Focus(check);
        _ = Key(host, HyperPresentation.Core.Input.Key.Space, KeyModifiers.None);

        await Assert.That(changes).IsEquivalentTo([false]);
        await Assert.That(check.IsChecked).IsFalse();
    }

    /// <summary>Verifies that typing, Backspace and the arrow keys edit a field and signal each edit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_TypingEditsAtTheCaret()
    {
        using var frame = new CpuFrame(Side, Side);
        var field = new TextField();
        var column = new Column();
        column.Add(field);
        using var host = Host(frame, column);
        var edits = new List<string>();
        using var subscription = field.TextChanged.SubscribeSafe(edits.Add);
        host.Focus(field);

        Type(host, "abd");
        _ = Key(host, HyperPresentation.Core.Input.Key.Left, KeyModifiers.None);
        Type(host, "c");
        _ = Key(host, HyperPresentation.Core.Input.Key.End, KeyModifiers.None);
        _ = Key(host, HyperPresentation.Core.Input.Key.Back, KeyModifiers.None);

        await Assert.That(field.Text).IsEqualTo("abc");
        await Assert.That(edits).IsEquivalentTo(["a", "ab", "abd", "abcd", "abc"]);
    }

    /// <summary>Verifies that the arrow keys step a slider, the page keys step ten times and End goes to the most.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Slider_KeysStepTheValue()
    {
        using var frame = new CpuFrame(Side, Side);
        var slider = new Slider { Minimum = 0, Maximum = Most, Step = 1 };
        var column = new Column();
        column.Add(slider);
        using var host = Host(frame, column);
        host.Focus(slider);

        _ = Key(host, HyperPresentation.Core.Input.Key.Right, KeyModifiers.None);
        var stepped = slider.Value;
        _ = Key(host, HyperPresentation.Core.Input.Key.PageUp, KeyModifiers.None);
        var paged = slider.Value;
        _ = Key(host, HyperPresentation.Core.Input.Key.End, KeyModifiers.None);

        await Assert.That(stepped).IsEqualTo(1);
        await Assert.That(paged).IsEqualTo(1 + PageSteps);
        await Assert.That(slider.Value).IsEqualTo(slider.Maximum);
    }

    /// <summary>Verifies that choosing a radio button turns the others of its set off and leaves another set alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Radio_ChoosingTurnsTheSetOff()
    {
        using var frame = new CpuFrame(Side, Side);
        var a = new RadioButton { Text = "A", IsChecked = true };
        var b = new RadioButton { Text = "B" };
        var other = new RadioButton { Text = "Other", GroupName = "second", IsChecked = true };
        var column = new Column();
        column.Add(a);
        column.Add(b);
        column.Add(other);
        using var host = Host(frame, column);

        Click(host, b.Bounds);

        await Assert.That(a.IsChecked).IsFalse();
        await Assert.That(b.IsChecked).IsTrue();
        await Assert.That(other.IsChecked).IsTrue();
    }

    /// <summary>Verifies that a combo box opens on a click, moves its highlight with the arrows and chooses with Enter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBox_OpensAndChoosesFromTheKeyboard()
    {
        using var frame = new CpuFrame(Side, Side);
        var combo = new ComboBox { Items = ["Light", "Dark", "Auto"], SelectedIndex = 0 };
        var column = new Column();
        column.Add(combo);
        using var host = Host(frame, column);
        var chosen = new List<int>();
        using var subscription = combo.SelectionChanged.SubscribeSafe(chosen.Add);

        Click(host, combo.Bounds);
        var open = host.OpenList;
        _ = Key(host, HyperPresentation.Core.Input.Key.Down, KeyModifiers.None);
        _ = Key(host, HyperPresentation.Core.Input.Key.Down, KeyModifiers.None);
        _ = Key(host, HyperPresentation.Core.Input.Key.Enter, KeyModifiers.None);

        await Assert.That(open).IsEqualTo(combo);
        await Assert.That(host.OpenList).IsNull();
        await Assert.That(combo.SelectedText).IsEqualTo("Auto");
        await Assert.That(chosen).IsEquivalentTo([1 + 1]);
    }

    /// <summary>Verifies that Enter presses the default button from a text field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_PressesTheDefaultButton()
    {
        using var frame = new CpuFrame(Side, Side);
        var field = new TextField();
        var ok = new Button { Text = "OK", IsDefault = true };
        var column = new Column();
        column.Add(field);
        column.Add(ok);
        using var host = Host(frame, column);
        var clicks = 0;
        using var subscription = ok.Clicked.SubscribeSafe(_ => clicks++);
        host.Focus(field);

        _ = Key(host, HyperPresentation.Core.Input.Key.Enter, KeyModifiers.None);

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame whose backend the look draws with.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Side, Side));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Presses and releases the left button in the middle of a box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(ElementHost host, in LayoutRect bounds)
    {
        Press(host, bounds);
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, MiddleX(bounds), MiddleY(bounds), (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses the left button in the middle of a box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bounds">The box.</param>
    private static void Press(ElementHost host, in LayoutRect bounds) =>
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, MiddleX(bounds), MiddleY(bounds), (uint)PointerButtons.Left, 0));

    /// <summary>Presses a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the tree used it.</returns>
    private static bool Key(ElementHost host, Key key, KeyModifiers held) =>
        ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));

    /// <summary>Types text.</summary>
    /// <param name="host">The host.</param>
    /// <param name="text">The text.</param>
    private static void Type(ElementHost host, string text)
    {
        foreach (var character in text)
        {
            _ = ElementInput.Handle(host, new(WindowEventKind.TextInput, 0, 0, character, 0));
        }
    }

    /// <summary>Gets the middle column of a box.</summary>
    /// <param name="bounds">The box.</param>
    /// <returns>The column.</returns>
    private static int MiddleX(in LayoutRect bounds) => (int)(bounds.X + (bounds.Width / (1 + 1)));

    /// <summary>Gets the middle row of a box.</summary>
    /// <param name="bounds">The box.</param>
    /// <returns>The row.</returns>
    private static int MiddleY(in LayoutRect bounds) => (int)(bounds.Y + (bounds.Height / (1 + 1)));
}
