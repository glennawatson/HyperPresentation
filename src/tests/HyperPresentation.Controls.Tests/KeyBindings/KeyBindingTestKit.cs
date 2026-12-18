// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Shared helpers of the key binding tests: chords as text, and generators of chords.</summary>
internal static class KeyBindingTestKit
{
    /// <summary>The window width the editor tests use.</summary>
    internal const int Width = 800;

    /// <summary>The window height the editor tests use.</summary>
    internal const int Height = 600;

    /// <summary>The highest value of the four modifier bits together.</summary>
    internal const int AllModifiers = 15;

    /// <summary>The id of the first host action.</summary>
    internal const string SaveId = "file.save";

    /// <summary>The id of the second host action.</summary>
    internal const string OpenId = "file.open";

    /// <summary>Gets a generator of chords with any key but none, held with any modifiers.</summary>
    internal static Gen<KeyChord> ChordsWithAKey { get; } = Gen.Select(
        Gen.Enum<Key>().Where(static key => key != Key.Other),
        Gen.Int[0, AllModifiers],
        static (key, held) => new KeyChord(key, (KeyModifiers)held));

    /// <summary>Gets a generator of any key held with any modifiers, the empty chord included.</summary>
    internal static Gen<KeyChord> AnyChord { get; } = Gen.Select(
        Gen.Enum<Key>(),
        Gen.Int[0, AllModifiers],
        static (key, held) => new KeyChord(key, (KeyModifiers)held));

    /// <summary>Reads a stored chord.</summary>
    /// <param name="text">The text, such as "Ctrl+S".</param>
    /// <returns>The chord.</returns>
    internal static KeyChord Chord(string text) => KeyChord.Parse(text);

    /// <summary>Writes the chords of an action as stored text joined by commas.</summary>
    /// <param name="registry">The registry.</param>
    /// <param name="id">The action's id.</param>
    /// <returns>The text, which is empty when the action has no key.</returns>
    internal static string Chords(KeyBindingRegistry registry, string id) => Chords(registry.Snapshot, id);

    /// <summary>Writes the chords of an action as stored text joined by commas.</summary>
    /// <param name="snapshot">The bindings.</param>
    /// <param name="id">The action's id.</param>
    /// <returns>The text, which is empty when the action has no key.</returns>
    internal static string Chords(KeyBindingSnapshot snapshot, string id) =>
        string.Join(',', snapshot.Bindings[snapshot.IndexOf(id)].Chords.Select(KeyChordText.Write));

    /// <summary>Writes what a chord the person presses becomes for the controls.</summary>
    /// <param name="snapshot">The bindings.</param>
    /// <param name="pressed">The chord pressed, as stored text.</param>
    /// <returns>The chord the controls get as stored text, or empty when the key does nothing.</returns>
    internal static string Translated(KeyBindingSnapshot snapshot, string pressed) => KeyChordText.Write(snapshot.Translate(Chord(pressed)));
}
