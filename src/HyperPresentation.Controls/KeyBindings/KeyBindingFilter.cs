// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>What to look for in a list of bindings: words in the name, the keys someone remembers, or a category.</summary>
/// <param name="Text">Words that must appear in the action's label, description, category or id, ignoring case; empty for any.</param>
/// <param name="Chord">A chord the action must have now; the empty chord for any.</param>
/// <param name="Category">The category the action must be in, ignoring case; empty for any.</param>
[DebuggerDisplay("KeyBindingFilter: '{Text}' {Chord} '{Category}'")]
public readonly record struct KeyBindingFilter(string Text, KeyChord Chord, string Category)
{
    /// <summary>Gets a value indicating whether the filter looks for nothing and so lets every binding through.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Text) && Chord.IsEmpty && string.IsNullOrEmpty(Category);

    /// <summary>Gets whether a binding passes the filter.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns><see langword="true"/> when every part of the filter that is set matches.</returns>
    public bool Matches(KeyBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return (Chord.IsEmpty || binding.Chords.Contains(Chord))
            && (string.IsNullOrEmpty(Category) || string.Equals(binding.Action.Category, Category, StringComparison.OrdinalIgnoreCase))
            && ContainsWords(binding.Action);
    }

    /// <summary>Gets whether a word is inside a text, ignoring case.</summary>
    /// <param name="word">The word.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Found(string word, string text) => text.Contains(word, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets whether every word of the filter's text is somewhere in an action's names.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/> when the text is empty or every word is found.</returns>
    private bool ContainsWords(KeyAction action)
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            return true;
        }

        foreach (var word in Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Found(word, action.Label) && !Found(word, action.Description) && !Found(word, action.Category) && !Found(word, action.Id))
            {
                return false;
            }
        }

        return true;
    }
}
