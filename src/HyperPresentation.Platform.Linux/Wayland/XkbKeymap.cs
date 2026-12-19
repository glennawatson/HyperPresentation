// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// The keyboard layout a Wayland compositor sends: which key symbol each key gives in each layout group and at each shift level. It is
/// read from the XKB map text, so keys type what the user's layout says rather than what a US keyboard has in the same place.
/// </summary>
[DebuggerDisplay("XkbKeymap: {GroupCount} groups")]
public sealed class XkbKeymap
{
    /// <summary>The layout groups kept for a key.</summary>
    public static readonly int Groups = 4;

    /// <summary>The shift levels kept for a group: plain, Shift, the third level and the third level with Shift.</summary>
    public static readonly int Levels = 4;

    /// <summary>The key codes a map can name.</summary>
    internal const int Keys = 256;

    /// <summary>The key symbols by key code, group and level.</summary>
    private readonly uint[] _symbols;

    /// <summary>Initializes a new instance of the <see cref="XkbKeymap"/> class.</summary>
    /// <param name="symbols">The key symbols by key code, group and level.</param>
    /// <param name="groupCount">The groups the map uses.</param>
    private XkbKeymap(uint[] symbols, int groupCount)
    {
        _symbols = symbols;
        GroupCount = groupCount;
    }

    /// <summary>Gets the layout groups the map uses, at least one.</summary>
    public int GroupCount { get; }

    /// <summary>Reads a map.</summary>
    /// <param name="text">The XKB map text.</param>
    /// <returns>The layout, or <see langword="null"/> when the text names no keys.</returns>
    public static XkbKeymap? Parse(ReadOnlySpan<byte> text)
    {
        var codes = new Dictionary<string, int>(StringComparer.Ordinal);
        var symbols = new uint[Keys * Groups * Levels];
        var groups = 0;
        var words = new XkbTokens(text);
        while (words.Next(out var word))
        {
            if (word.SequenceEqual("xkb_keycodes"u8))
            {
                XkbKeymapParsing.ReadKeycodes(ref words, codes);
            }
            else if (word.SequenceEqual("xkb_symbols"u8))
            {
                groups = XkbKeymapParsing.ReadSymbols(ref words, codes, symbols);
            }
        }

        return groups == 0 ? null : new(symbols, groups);
    }

    /// <summary>Gets the key symbol of a key.</summary>
    /// <param name="keycode">The XKB key code, which is the kernel's key code plus eight.</param>
    /// <param name="group">The layout group in use.</param>
    /// <param name="level">The shift level.</param>
    /// <returns>The key symbol, or 0 when the key has none there.</returns>
    public uint Symbol(uint keycode, int group, int level)
    {
        if (keycode >= Keys || (uint)level >= Levels)
        {
            return 0;
        }

        // A group the key does not have wraps to its first, as XKB does by default.
        var at = (int)keycode * Groups * Levels;
        var symbol = _symbols[at + (Math.Clamp(group, 0, Groups - 1) * Levels) + level];
        return symbol != 0 ? symbol : _symbols[at + level];
    }
}
