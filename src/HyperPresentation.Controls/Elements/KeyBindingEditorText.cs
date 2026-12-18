// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>The plain words the key binding editor shows and speaks. Short sentences, one idea each, and nothing that relies on colour.</summary>
public static class KeyBindingEditorText
{
    /// <summary>Gets the instructions at the top.</summary>
    public static string Intro { get; } = "Choose Change next to an action, then press the keys you want. Escape cancels. Backspace removes the key.";

    /// <summary>Gets the hint of the search box, which also names it for a screen reader.</summary>
    public static string SearchHint { get; } = "Search actions by name";

    /// <summary>Gets the hint of the box that finds an action by its keys, which also names it for a screen reader.</summary>
    public static string FindHint { get; } = "Or press the keys you remember";

    /// <summary>Gets the name of the button that takes back the last change.</summary>
    public static string Undo { get; } = "Undo last change";

    /// <summary>Gets the name of the button that resets every action.</summary>
    public static string ResetAll { get; } = "Reset all shortcuts";

    /// <summary>Gets the name of the button that clears the search.</summary>
    public static string ClearSearch { get; } = "Clear search";

    /// <summary>Gets the name of the button that cancels recording.</summary>
    public static string CancelRecording { get; } = "Cancel";

    /// <summary>Gets the hint of the box that records the new keys.</summary>
    public static string RecordHint { get; } = "Press the new keys now";

    /// <summary>Gets what a chord list says when an action has no key.</summary>
    public static string NoKey { get; } = "No key";

    /// <summary>Gets the heading used for actions that have no category.</summary>
    public static string OtherCategory { get; } = "Other";

    /// <summary>Writes the chords of a binding as people read them, such as "Ctrl + S or F5".</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="chords">The chords.</param>
    /// <returns>The text, or "No key".</returns>
    public static string ChordsText(in InputConventions conventions, ImmutableArray<KeyChord> chords)
    {
        if (chords.IsDefaultOrEmpty)
        {
            return NoKey;
        }

        var text = new StringBuilder();
        foreach (var chord in chords)
        {
            AppendJoined(text, KeyChordText.Readable(conventions, chord));
        }

        return text.ToString();
    }

    /// <summary>Writes the chords of a binding for a screen reader.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="chords">The chords.</param>
    /// <returns>The text, or "No key".</returns>
    public static string SpokenText(in InputConventions conventions, ImmutableArray<KeyChord> chords)
    {
        if (chords.IsDefaultOrEmpty)
        {
            return NoKey;
        }

        var text = new StringBuilder();
        foreach (var chord in chords)
        {
            AppendJoined(text, KeyChordText.Spoken(conventions, chord));
        }

        return text.ToString();
    }

    /// <summary>Writes the line under an action: whether it was changed, its default, what it does, and any other action that shares its keys.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="snapshot">The bindings.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>The hint.</returns>
    public static string Hint(in InputConventions conventions, KeyBindingSnapshot snapshot, KeyBinding binding)
    {
        var hint = new StringBuilder();
        var standard = ChordsText(conventions, binding.Standard);
        _ = binding.IsChanged ? hint.Append($"Changed. The default is {standard}.") : hint.Append($"Default: {standard}.");
        if (binding.Action.Description.Length > 0)
        {
            _ = hint.Append(' ').Append(binding.Action.Description);
        }

        if (!binding.Chords.IsDefaultOrEmpty)
        {
            foreach (var chord in binding.Chords)
            {
                AppendShared(hint, conventions, snapshot.Conflicts(binding.Action.Id, chord), chord);
            }
        }

        return hint.ToString();
    }

    /// <summary>Writes what the editor says when the keys just pressed belong to another action.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="chord">The chord.</param>
    /// <param name="label">The label of the action that wants it.</param>
    /// <param name="others">The actions that have it.</param>
    /// <returns>The explanation and the one-step fix.</returns>
    public static string ConflictText(in InputConventions conventions, KeyChord chord, string label, ImmutableArray<KeyBinding> others)
    {
        var keys = KeyChordText.Readable(conventions, chord);
        return $"{keys} is already used by {Names(others)}. Use it for {label} instead? {Names(others)} will have no key for it.";
    }

    /// <summary>Joins the labels of bindings with "and".</summary>
    /// <param name="bindings">The bindings.</param>
    /// <returns>The labels, such as "Open and Close".</returns>
    public static string Names(ImmutableArray<KeyBinding> bindings)
    {
        if (bindings.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        var names = new StringBuilder();
        for (var i = 0; i < bindings.Length; i++)
        {
            if (i > 0)
            {
                _ = names.Append(i == bindings.Length - 1 ? " and " : ", ");
            }

            _ = names.Append(bindings[i].Action.Label);
        }

        return names.ToString();
    }

    /// <summary>Writes the header of a category: its name and how many actions it holds.</summary>
    /// <param name="category">The category, or empty.</param>
    /// <param name="count">The actions in it.</param>
    /// <returns>The header.</returns>
    public static string CategoryHeader(string category, int count)
    {
        ArgumentNullException.ThrowIfNull(category);
        return $"{(category.Length == 0 ? OtherCategory : category)} ({count})";
    }

    /// <summary>Writes how many actions are shown.</summary>
    /// <param name="shown">The actions shown.</param>
    /// <param name="total">All the actions.</param>
    /// <returns>The sentence.</returns>
    public static string Count(int shown, int total) =>
        shown == total ? $"Showing all {total} actions." : $"Showing {shown} of {total} actions.";

    /// <summary>Writes a sentence for a wrapping label, which reads its text as markup, so no character of the sentence is taken for markup.</summary>
    /// <param name="sentence">The sentence.</param>
    /// <returns>The markup that shows the sentence as it is.</returns>
    public static string Plain(string sentence)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        var markup = new StringBuilder(sentence.Length);
        foreach (var character in sentence)
        {
            if (character is '\\' or '*' or '`' or '[' or ']')
            {
                _ = markup.Append('\\');
            }

            _ = markup.Append(character);
        }

        return markup.ToString();
    }

    /// <summary>
    /// Writes a sentence for a wrapping label in bold. Text inside bold marks is taken as it is, so only a star could end it early;
    /// a sentence with one is shown plain, not bold.
    /// </summary>
    /// <param name="sentence">The sentence.</param>
    /// <returns>The markup.</returns>
    public static string Strong(string sentence)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        return sentence.Contains('*') ? Plain(sentence) : $"**{sentence}**";
    }

    /// <summary>Adds a sentence about the other actions that share a chord.</summary>
    /// <param name="hint">The hint so far.</param>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="others">The other actions that have the chord.</param>
    /// <param name="chord">The chord.</param>
    private static void AppendShared(StringBuilder hint, in InputConventions conventions, ImmutableArray<KeyBinding> others, KeyChord chord)
    {
        if (!others.IsDefaultOrEmpty)
        {
            _ = hint.Append($" Warning: {KeyChordText.Readable(conventions, chord)} is also used by {Names(others)}.");
        }
    }

    /// <summary>Adds text to a list, after "or" when the list has something already.</summary>
    /// <param name="text">The list so far.</param>
    /// <param name="item">The item.</param>
    private static void AppendJoined(StringBuilder text, string item)
    {
        if (text.Length > 0)
        {
            _ = text.Append(" or ");
        }

        _ = text.Append(item);
    }
}
