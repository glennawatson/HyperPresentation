// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the keys a field's open suggestions take and what taking a suggestion does when none is lit.</summary>
public sealed class ElementSuggestionsTests
{
    /// <summary>Verifies that Up stops at the first suggestion, Enter with none lit and other keys go to the field, and Escape closes the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_WalksTheListAndLeavesOtherKeys()
    {
        var field = new TextField { Suggestions = ["apple", "apricot"] };
        var column = new Column();
        column.Add(field);
        using var driver = new ElementDriver(column);
        field.Text = "ap";
        ElementSuggestions.Update(driver.Host, field);

        var enterUnlit = ElementSuggestions.Key(driver.Host, field, Key.Enter);
        var up = ElementSuggestions.Key(driver.Host, field, Key.Up);
        var lit = field.SuggestionList.SelectedIndex;
        var letter = ElementSuggestions.Key(driver.Host, field, Key.A);
        var escape = ElementSuggestions.Key(driver.Host, field, Key.Escape);

        await Assert.That(enterUnlit).IsFalse();
        await Assert.That(up).IsTrue();
        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(letter).IsFalse();
        await Assert.That(escape).IsTrue();
        await Assert.That(driver.Host.Popup).IsNull();
    }

    /// <summary>Verifies that taking a suggestion with none lit, or one whose match has since gone, leaves the text alone and closes the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Take_AfterTheMatchesEmptied_KeepsTheText()
    {
        // The list shows the field's one array of matches, which the next update clears in place.
        var field = new TextField { Suggestions = ["apple", "apricot"] };
        var column = new Column();
        column.Add(field);
        using var driver = new ElementDriver(column);
        field.Text = "ap";
        ElementSuggestions.Update(driver.Host, field);
        ElementSuggestions.Take(driver.Host, field);
        var unlit = field.Text;
        ElementSuggestions.Update(driver.Host, field);
        field.SuggestionList.SelectedIndex = 1;
        field.Matches.Clear();

        ElementSuggestions.Take(driver.Host, field);

        await Assert.That(unlit).IsEqualTo("ap");
        await Assert.That(field.Text).IsEqualTo("ap");
        await Assert.That(driver.Host.Popup).IsNull();
    }
}
