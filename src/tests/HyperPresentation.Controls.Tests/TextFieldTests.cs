// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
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
