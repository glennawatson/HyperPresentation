// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Reads the access key a label marks: an underscore before a character makes it the key that chooses the item, shown underlined,
/// as <c>_File</c> chooses File with F. Two underscores write one. Only the first mark counts, and a mark on a character with no
/// key of its own is still underlined.
/// </summary>
public static class AccessKeys
{
    /// <summary>The character that marks the access key.</summary>
    /// <remarks>Internal: a public constant is copied into callers, so changing the mark later would never reach them.</remarks>
    internal const char Mark = '_';

    /// <summary>The key of each letter and figure.</summary>
    private static readonly Dictionary<char, Key> KeysByCharacter = new()
    {
        ['A'] = Key.A, ['B'] = Key.B, ['C'] = Key.C, ['D'] = Key.D, ['E'] = Key.E, ['F'] = Key.F, ['G'] = Key.G, ['H'] = Key.H, ['I'] = Key.I,
        ['J'] = Key.J, ['K'] = Key.K, ['L'] = Key.L, ['M'] = Key.M, ['N'] = Key.N, ['O'] = Key.O, ['P'] = Key.P, ['Q'] = Key.Q, ['R'] = Key.R,
        ['S'] = Key.S, ['T'] = Key.T, ['U'] = Key.U, ['V'] = Key.V, ['W'] = Key.W, ['X'] = Key.X, ['Y'] = Key.Y, ['Z'] = Key.Z,
        ['0'] = Key.Digit0, ['1'] = Key.Digit1, ['2'] = Key.Digit2, ['3'] = Key.Digit3, ['4'] = Key.Digit4,
        ['5'] = Key.Digit5, ['6'] = Key.Digit6, ['7'] = Key.Digit7, ['8'] = Key.Digit8, ['9'] = Key.Digit9,
    };

    /// <summary>Gets the reading of empty text.</summary>
    public static AccessText None { get; } = new(string.Empty, -1, Key.Other);

    /// <summary>Reads a label.</summary>
    /// <param name="text">The label as written.</param>
    /// <returns>The text shown, where the access key is in it, and its key.</returns>
    public static AccessText Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.IndexOf(Mark) < 0)
        {
            return new(text, -1, Key.Other);
        }

        var shown = new StringBuilder(text.Length);
        var index = -1;
        for (var i = 0; i < text.Length; i++)
        {
            // A mark at the very end marks nothing and is shown as written.
            if (text[i] == Mark && i + 1 < text.Length)
            {
                i++;
                index = index < 0 && text[i] != Mark ? shown.Length : index;
            }

            _ = shown.Append(text[i]);
        }

        var written = shown.ToString();
        return new(written, index, index < 0 ? Key.Other : KeyOf(written[index]));
    }

    /// <summary>Gets the key of a character, matched without case.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The key, or <see cref="Key.Other"/> when no key of its own types it.</returns>
    private static Key KeyOf(char character) => KeysByCharacter.TryGetValue(char.ToUpperInvariant(character), out var key) ? key : Key.Other;
}
