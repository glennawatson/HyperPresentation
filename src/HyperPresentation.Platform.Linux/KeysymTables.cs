// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Text;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux;

/// <summary>
/// The key symbols by name, and the characters they type, from a table in this assembly, so that keyboards need no X11 library.
/// </summary>
[DebuggerDisplay("KeysymTables")]
internal static class KeysymTables
{
    /// <summary>The name of the table among this assembly's resources.</summary>
    private const string Resource = "HyperPresentation.Platform.Linux.Keysyms.txt";

    /// <summary>A character past Latin 1 has this added to its number to make its key symbol.</summary>
    private const uint UnicodeOffset = 0x01000000;

    /// <summary>The last character whose key symbol is its own number.</summary>
    private const uint LastLatin = 0xFF;

    /// <summary>The last Unicode character.</summary>
    private const uint LastCharacter = 0x10FFFF;

    /// <summary>The longest name looked for.</summary>
    private const int LongestName = 64;

    /// <summary>Where the symbol starts on a line of characters, after the equals sign and a space.</summary>
    private const int SymbolStart = 2;

    /// <summary>The table, read when a key is first looked up.</summary>
    private static readonly Lazy<Table> Symbols = new(Load);

    /// <summary>Finds the key symbol a name stands for.</summary>
    /// <param name="name">The name, such as <c>adiaeresis</c>, <c>Cyrillic_a</c> or <c>U20AC</c>.</param>
    /// <returns>The key symbol, or 0 when the name is not known.</returns>
    internal static uint Find(ReadOnlySpan<byte> name)
    {
        if (name.IsEmpty || name.Length > LongestName)
        {
            return 0;
        }

        Span<char> characters = stackalloc char[LongestName];
        for (var at = 0; at < name.Length; at++)
        {
            characters[at] = (char)name[at];
        }

        return Symbols.Value.Names.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(characters[..name.Length], out var symbol)
            ? symbol
            : Numbered(name);
    }

    /// <summary>Gives the character a key symbol of the older script sets types.</summary>
    /// <param name="symbol">The key symbol.</param>
    /// <returns>The Unicode scalar value, or 0 when it types none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Character(uint symbol) => Symbols.Value.Characters.GetValueOrDefault(symbol);

    /// <summary>Reads a name that gives a character by its number, as in <c>U20AC</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The key symbol, or 0 when the name is of another kind.</returns>
    private static uint Numbered(ReadOnlySpan<byte> name)
    {
        if (name[0] != (byte)'U' || !Utf8Parser.TryParse(name[1..], out uint number, out var read, 'X') || read != name.Length - 1 || number > LastCharacter)
        {
            return 0;
        }

        return number > LastLatin ? number + UnicodeOffset : number;
    }

    /// <summary>Reads the table: lines of a name and its symbol, and lines of an equals sign, a symbol and the character it types.</summary>
    /// <returns>The table.</returns>
    private static Table Load()
    {
        using var reader = new StreamReader(typeof(KeysymTables).Assembly.GetManifestResourceStream(Resource)!);
        var table = new Table([with(StringComparer.Ordinal)], []);
        while (reader.ReadLine() is { } line)
        {
            if (line[0] == '#')
            {
                continue;
            }

            var space = line.LastIndexOf(' ');
            var last = uint.Parse(line.AsSpan(space + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (line[0] == '=')
            {
                table.Characters[uint.Parse(line.AsSpan(SymbolStart, space - SymbolStart), NumberStyles.HexNumber, CultureInfo.InvariantCulture)] = last;
            }
            else
            {
                table.Names[line[..space]] = last;
            }
        }

        return table;
    }

    /// <summary>The names' symbols and the symbols' characters.</summary>
    /// <param name="Names">The symbol of each name.</param>
    /// <param name="Characters">The character each symbol types.</param>
    private sealed record Table(Dictionary<string, uint> Names, Dictionary<uint, uint> Characters);
}
