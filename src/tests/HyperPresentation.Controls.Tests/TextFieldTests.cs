// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a text field's properties, edits, selection and the password mask.</summary>
public sealed class TextFieldTests
{
    /// <summary>Three characters.</summary>
    private const int Three = 3;

    /// <summary>Two edits or characters.</summary>
    private const int Two = 2;

    /// <summary>Verifies a field that asks for the keyboard gets it each time its bar is shown or added, and one that does not ask never does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TakesFocusWhenShown_FollowsItsBar()
    {
        const int side = 300;
        var root = new Column();
        var plain = new Row { IsVisible = false };
        plain.Add(new TextField());
        var bar = new Row { IsVisible = false };
        var box = new TextField { TakesFocusWhenShown = true };
        bar.Add(new Label { Text = "Find" });
        bar.Add(box);
        root.Add(plain);
        root.Add(bar);
        using var driver = new ElementDriver(root, side, side);
        plain.IsVisible = true;
        var afterPlain = driver.Host.Focused;
        bar.IsVisible = true;
        var afterShown = driver.Host.Focused;
        driver.Host.Focus(null);
        _ = Panels.Remove(root, bar);
        root.Add(bar);
        var afterAdded = driver.Host.Focused;
        driver.Host.Focus(null);
        root.IsEnabled = false;
        bar.IsVisible = false;
        bar.IsVisible = true;

        await Assert.That(afterPlain).IsNull();
        await Assert.That(afterShown).IsSameReferenceAs(box);
        await Assert.That(afterAdded).IsSameReferenceAs(box);
        await Assert.That(driver.Host.Focused).IsNull();
    }

    /// <summary>Verifies Enter signals the text to what follows it, and otherwise presses the window's default button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_SubmitsTheText()
    {
        var field = new TextField { Text = "12" };
        var ok = new Button { Text = "OK", IsDefault = true };
        var root = new Column();
        root.Add(field);
        root.Add(ok);
        using var driver = new ElementDriver(root);
        var pressed = 0;
        using var presses = ok.Clicked.SubscribeSafe(_ => pressed++);
        driver.Host.Focus(field);
        _ = driver.Key(Key.Enter);
        var alone = pressed;
        var texts = new List<string>();
        using (field.Submitted.SubscribeSafe(texts.Add))
        {
            _ = driver.Key(Key.Enter);
            field.IsEnabled = false;
            _ = field.Submit();
        }

        await Assert.That(alone).IsEqualTo(1);
        await Assert.That(pressed).IsEqualTo(1);
        await Assert.That(texts).IsEquivalentTo(["12"]);
    }

    /// <summary>Verifies that null values become empty, setting the same text again changes nothing, and edits signal only changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_CleanTheirValues()
    {
        var field = new TextField { Text = null!, Placeholder = null!, Error = null!, Suggestions = null!, Columns = AtRunTime.Value(0), Rows = AtRunTime.Value(0) };
        var edits = new List<string>();
        using var watch = field.TextChanged.SubscribeSafe(edits.Add);

        field.Text = "abc";
        field.Text = "abc";
        field.Edit("abc", 1);
        field.Edit(null!, 0);
        field.Edit("x", 1);
        field.IsReadOnly = true;
        field.Edit("y", 1);
        field.IsReadOnly = false;
        field.IsEnabled = false;
        field.Edit("z", 1);

        await Assert.That(field.Placeholder).IsEmpty();
        await Assert.That(field.Error).IsEmpty();
        await Assert.That(field.Suggestions.Count).IsEqualTo(0);
        await Assert.That(field.Columns).IsEqualTo(1);
        await Assert.That(field.Rows).IsEqualTo(1);
        await Assert.That(edits.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies the selection and caret stay in the text when it shrinks, and selecting reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Selection_StaysInsideTheText()
    {
        var field = new TextField { Text = "hello" };

        field.Select(1, Three);
        var selected = field.SelectedText;
        field.Select(-1, -1);
        var none = field.SelectedText;
        field.MoveCaret(1, true);
        field.Text = "hi";
        field.MoveCaret(Three * Three, true);

        await Assert.That(selected).IsEqualTo("ell");
        await Assert.That(none).IsEmpty();
        await Assert.That(field.Caret).IsEqualTo(Two);
        await Assert.That(field.SelectionStart).IsEqualTo(Two);
    }

    /// <summary>Verifies a password shows as dots, made again when its length changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Password_ShowsDots()
    {
        var field = new TextField { Kind = TextFieldKind.Password, Text = "abc" };

        var first = field.Shown;
        var again = field.Shown;
        field.Text = "abcd";
        var longer = field.Shown;
        field.Kind = TextFieldKind.Search;

        await Assert.That(first).DoesNotContain("a");
        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(longer.Length).IsEqualTo(Three + 1);
        await Assert.That(field.Shown).IsEqualTo("abcd");
        await Assert.That(field.SuggestionList.Parent).IsSameReferenceAs(field);
    }
}
