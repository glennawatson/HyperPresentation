// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Offers a field's suggestions as the user types: the ones that hold the text open in a list under the field, which Down and Up walk
/// and Enter or a click takes, while the keyboard stays in the field. Escape closes the list.
/// </summary>
internal static class ElementSuggestions
{
    /// <summary>The most suggestions the list shows.</summary>
    private const int MostShown = 8;

    /// <summary>Finds the suggestions that hold the field's text, and opens, fills or closes the list.</summary>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    internal static void Update(ElementHost host, TextField field)
    {
        if (field.Suggestions.Count == 0)
        {
            return;
        }

        var list = field.SuggestionList;
        var matches = field.Matches;
        matches.Clear();
        var text = field.Text;
        for (var i = 0; i < field.Suggestions.Count && matches.Count < MostShown && text.Length > 0; i++)
        {
            var suggestion = field.Suggestions[i];
            if (suggestion.Contains(text, StringComparison.OrdinalIgnoreCase) && !suggestion.Equals(text, StringComparison.Ordinal))
            {
                matches.Add(suggestion);
            }
        }

        if (matches.Count == 0)
        {
            Close(host, field);
            return;
        }

        // The list keeps one array of matches, so a new set is shown by asking for layout rather than by a new list.
        list.Items = matches;
        list.SelectedIndex = -1;
        list.VisibleRows = matches.Count;
        list.Invalidate(true);
        host.OpenPopup(list, false);
    }

    /// <summary>Lets a field with its suggestions open use a key: Down and Up walk them, Enter takes the one lit, Escape closes them.</summary>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, TextField field, Key key)
    {
        var list = field.SuggestionList;
        if (host.Popup != list)
        {
            return false;
        }

        switch (key)
        {
            case Core.Input.Key.Down or Core.Input.Key.Up:
            {
                list.Choose(Math.Clamp(list.SelectedIndex + (key == Core.Input.Key.Down ? 1 : -1), 0, list.Items.Count - 1));
                return true;
            }

            case Core.Input.Key.Enter when list.SelectedIndex >= 0:
            {
                Take(host, field);
                return true;
            }

            case Core.Input.Key.Escape:
            {
                Close(host, field);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Puts the lit suggestion in the field, with the caret at its end, and closes the list.</summary>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    internal static void Take(ElementHost host, TextField field)
    {
        var list = field.SuggestionList;
        if (list.SelectedIndex >= 0 && list.SelectedIndex < list.Items.Count)
        {
            var chosen = list.Items[list.SelectedIndex];
            field.Edit(chosen, chosen.Length);
        }

        Close(host, field);
    }

    /// <summary>Closes a field's suggestions.</summary>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    internal static void Close(ElementHost host, TextField field)
    {
        if (host.Popup == field.SuggestionList)
        {
            host.ClosePopup();
        }
    }
}
