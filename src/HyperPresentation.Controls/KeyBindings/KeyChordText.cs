// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// Reads and writes a <see cref="KeyChord"/> as text without allocating: the stored form such as <c>Ctrl+Shift+P</c>, the readable form
/// such as <c>Ctrl + Shift + P</c>, and the spoken form a screen reader says clearly.
/// </summary>
public static class KeyChordText
{
    /// <summary>The longest chord text read, in characters; longer text is not a chord.</summary>
    /// <remarks>Internal: a const is copied into callers, and the public <see cref="MaxLength"/> gives the same number.</remarks>
    internal const int LongestChord = 64;

    /// <summary>The separator between the parts of a stored chord.</summary>
    private const char Separator = '+';

    /// <summary>The prefix of a digit key's name.</summary>
    private const string DigitPrefix = "Digit";

    /// <summary>The keys by name, ignoring case. It is built once and never changed, so any thread may read it.</summary>
    private static readonly Dictionary<string, Key> KeysByName = BuildKeys();

    /// <summary>The modifiers by name, ignoring case. It is built once and never changed, so any thread may read it.</summary>
    private static readonly Dictionary<string, KeyModifiers> ModifiersByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = KeyModifiers.Control,
        ["Control"] = KeyModifiers.Control,
        ["Shift"] = KeyModifiers.Shift,
        ["Alt"] = KeyModifiers.Alt,
        ["Meta"] = KeyModifiers.Meta,
        ["Cmd"] = KeyModifiers.Meta,
        ["Command"] = KeyModifiers.Meta,
        ["Win"] = KeyModifiers.Meta,
    };

    /// <summary>The stored name of each key, indexed by the key's number; an empty name is not a key.</summary>
    private static readonly string[] NamesByKey = BuildNames();

    /// <summary>The key of each digit, indexed by the digit.</summary>
    private static readonly Key[] DigitKeys = BuildDigits();

    /// <summary>Gets the longest chord text read, in characters; longer text is not a chord.</summary>
    public static int MaxLength { get; } = LongestChord;

    /// <summary>Reads a stored chord such as <c>Ctrl+Shift+S</c>. Names are not case sensitive.</summary>
    /// <param name="text">The text.</param>
    /// <param name="chord">The chord, or the empty chord when the text is not one.</param>
    /// <returns><see langword="true"/> when the text is a chord.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, out KeyChord chord)
    {
        chord = default;
        if (text.IsWhiteSpace() || text.Length > LongestChord)
        {
            return false;
        }

        var modifiers = KeyModifiers.None;
        var modifierLookup = ModifiersByName.GetAlternateLookup<ReadOnlySpan<char>>();
        for (var at = text.IndexOf(Separator); at >= 0; at = text.IndexOf(Separator))
        {
            if (!modifierLookup.TryGetValue(text[..at].Trim(), out var modifier))
            {
                return false;
            }

            modifiers |= modifier;
            text = text[(at + 1)..];
        }

        if (!TryKey(text.Trim(), out var key))
        {
            return false;
        }

        chord = new(key, modifiers);
        return true;
    }

    /// <summary>Reads a stored chord from UTF-8 text.</summary>
    /// <param name="utf8">The text.</param>
    /// <param name="chord">The chord, or the empty chord when the text is not one.</param>
    /// <returns><see langword="true"/> when the text is a chord.</returns>
    public static bool TryParse(ReadOnlySpan<byte> utf8, out KeyChord chord)
    {
        chord = default;
        if (utf8.Length > LongestChord)
        {
            return false;
        }

        Span<char> characters = stackalloc char[LongestChord];
        var written = Encoding.UTF8.GetChars(utf8, characters);
        return TryParse(characters[..written], out chord);
    }

    /// <summary>Writes a chord in its stored form, such as <c>Ctrl+Alt+Shift+P</c>, which <see cref="TryParse(ReadOnlySpan{char}, out KeyChord)"/> reads back.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="written">The characters written.</param>
    /// <returns><see langword="true"/> when the chord has a key and fitted.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryFormat(KeyChord chord, Span<char> destination, out int written) =>
        TryWrite(chord, "+", false, KeyChordWords.Stored, destination, out written);

    /// <summary>Writes a chord in its stored form as UTF-8.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="written">The bytes written.</param>
    /// <returns><see langword="true"/> when the chord has a key and fitted.</returns>
    public static bool TryFormat(KeyChord chord, Span<byte> destination, out int written)
    {
        Span<char> characters = stackalloc char[LongestChord];
        written = 0;
        return TryFormat(chord, characters, out var count) && Encoding.UTF8.TryGetBytes(characters[..count], destination, out written);
    }

    /// <summary>Writes a chord in its stored form.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns>The text, or empty for a chord with no key.</returns>
    public static string Write(KeyChord chord)
    {
        Span<char> characters = stackalloc char[LongestChord];
        return TryFormat(chord, characters, out var count) ? new(characters[..count]) : string.Empty;
    }

    /// <summary>Writes a chord for people to read, with spaces round the plus signs, such as <c>Ctrl + Shift + P</c>, in the words the platform uses.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>The text, or empty for a chord with no key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Readable(in InputConventions conventions, KeyChord chord) =>
        Compose(chord, " + ", true, conventions.SymbolShortcuts ? KeyChordWords.Mac : KeyChordWords.Plain);

    /// <summary>Writes a chord for a screen reader, in whole words joined by "plus", such as <c>Control plus Shift plus P</c>.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>The text, or empty for a chord with no key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Spoken(in InputConventions conventions, KeyChord chord) =>
        Compose(chord, " plus ", true, conventions.SymbolShortcuts ? KeyChordWords.SpokenMac : KeyChordWords.Spoken);

    /// <summary>Gets the stored name of a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The name, or empty for a key that has none.</returns>
    public static string NameOf(Key key) => (uint)key < (uint)NamesByKey.Length ? NamesByKey[(int)key] : string.Empty;

    /// <summary>Writes a chord into a new string.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="joiner">What goes between the parts.</param>
    /// <param name="named">Whether the key is written the way people say it.</param>
    /// <param name="words">The words for the modifiers.</param>
    /// <returns>The text, or empty for a chord with no key.</returns>
    private static string Compose(KeyChord chord, string joiner, bool named, in KeyChordWords words)
    {
        Span<char> characters = stackalloc char[LongestChord];
        return TryWrite(chord, joiner, named, words, characters, out var count) ? new(characters[..count]) : string.Empty;
    }

    /// <summary>Writes a chord.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="joiner">What goes between the parts.</param>
    /// <param name="named">Whether the key is written the way people say it.</param>
    /// <param name="words">The words for the modifiers.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="written">The characters written.</param>
    /// <returns><see langword="true"/> when the chord has a key and fitted.</returns>
    private static bool TryWrite(KeyChord chord, string joiner, bool named, in KeyChordWords words, Span<char> destination, out int written)
    {
        written = 0;
        var key = named ? words.KeyName(chord.Key) : NameOf(chord.Key);
        if (key.AsSpan().IsEmpty)
        {
            return false;
        }

        var at = 0;
        return AddModifier(chord.Modifiers, KeyModifiers.Control, words.Control, joiner, destination, ref at)
            && AddModifier(chord.Modifiers, KeyModifiers.Alt, words.Alt, joiner, destination, ref at)
            && AddModifier(chord.Modifiers, KeyModifiers.Shift, words.Shift, joiner, destination, ref at)
            && AddModifier(chord.Modifiers, KeyModifiers.Meta, words.Meta, joiner, destination, ref at)
            && Append(key, destination, ref at)
            && Done(at, out written);
    }

    /// <summary>Adds a modifier's word and the joiner after it when the modifier is held.</summary>
    /// <param name="held">The modifiers held.</param>
    /// <param name="modifier">The modifier.</param>
    /// <param name="word">Its word.</param>
    /// <param name="joiner">What follows the word.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="at">Where the next character goes.</param>
    /// <returns><see langword="true"/> when it was not held or fitted.</returns>
    private static bool AddModifier(KeyModifiers held, KeyModifiers modifier, string word, string joiner, Span<char> destination, ref int at) =>
        (held & modifier) == 0 || (Append(word, destination, ref at) && Append(joiner, destination, ref at));

    /// <summary>Adds text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="destination">Where to write.</param>
    /// <param name="at">Where the next character goes.</param>
    /// <returns><see langword="true"/> when it fitted.</returns>
    private static bool Append(string text, Span<char> destination, ref int at)
    {
        if (!text.AsSpan().TryCopyTo(destination[at..]))
        {
            return false;
        }

        at += text.Length;
        return true;
    }

    /// <summary>Reports the length written.</summary>
    /// <param name="at">The length.</param>
    /// <param name="written">The length, as an out value.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Done(int at, out int written)
    {
        written = at;
        return true;
    }

    /// <summary>Reads a key's name.</summary>
    /// <param name="name">The name, trimmed.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the name is a key.</returns>
    private static bool TryKey(ReadOnlySpan<char> name, out Key key)
    {
        key = Key.Other;
        if (name.IsEmpty || (name.Length > 1 && char.IsAsciiDigit(name[0])))
        {
            return false;
        }

        if (name.Length == 1 && char.IsAsciiDigit(name[0]))
        {
            key = DigitKeys[name[0] - '0'];
            return true;
        }

        return KeysByName.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(name, out key);
    }

    /// <summary>Builds the key of each digit.</summary>
    /// <returns>The keys, indexed by the digit.</returns>
    private static Key[] BuildDigits()
    {
        var digits = new Key[10];
        for (var digit = 0; digit < digits.Length; digit++)
        {
            digits[digit] = KeysByName[DigitPrefix + digit.ToString(System.Globalization.CultureInfo.InvariantCulture)];
        }

        return digits;
    }

    /// <summary>Builds the keys by name.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<string, Key> BuildKeys()
    {
        var keys = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in Enum.GetValues<Key>())
        {
            if (key != Key.Other)
            {
                keys[key.ToString()] = key;
            }
        }

        return keys;
    }

    /// <summary>Builds the stored name of each key.</summary>
    /// <returns>The names, indexed by the key's number.</returns>
    private static string[] BuildNames()
    {
        var values = Enum.GetValues<Key>();
        var largest = 0;
        foreach (var key in values)
        {
            largest = Math.Max(largest, (int)key);
        }

        var names = new string[largest + 1];
        Array.Fill(names, string.Empty);
        foreach (var key in values)
        {
            names[(int)key] = key == Key.Other ? string.Empty : key.ToString();
        }

        return names;
    }
}
