// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Sorts characters into the kinds a pattern's instructions tell apart, each character when it is first met. Any thread may
/// ask what is known; only the one holding the table's claim adds to it.
/// </summary>
[DebuggerDisplay("PatternKinds: {Count} of {Width}")]
internal sealed class PatternKinds
{
    /// <summary>The bit of a mask that says a character is part of a word.</summary>
    internal const ulong WordBit = 1UL << 63;

    /// <summary>The characters whose kinds are listed.</summary>
    internal const int Listed = 256;

    /// <summary>The slots of the kinds of other characters, a power of two.</summary>
    private const int Remembered = 256;

    /// <summary>The bits of a remembered entry that hold the kind.</summary>
    private const int KindBits = 16;

    /// <summary>For each kind, what the instructions make of it.</summary>
    private readonly ulong[] _masks;

    /// <summary>The different instructions that take a character.</summary>
    private readonly PatternStep[] _takers;

    /// <summary>The sets they name.</summary>
    private readonly PatternSet[] _sets;

    /// <summary>Whether being part of a word tells kinds apart.</summary>
    private readonly bool _words;

    /// <summary>Whether every kind is already known, as in a table made ahead.</summary>
    private readonly bool _closed;

    /// <summary>Other characters and one more than their kinds, each pair in one word so it is read whole.</summary>
    private uint[]? _others;

    /// <summary>The number of kinds.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="PatternKinds"/> class with no character sorted.</summary>
    /// <param name="takers">The different instructions that take a character.</param>
    /// <param name="sets">The sets they name.</param>
    /// <param name="words">Whether being part of a word counts.</param>
    /// <param name="width">The most kinds.</param>
    internal PatternKinds(PatternStep[] takers, PatternSet[] sets, bool words, int width)
    {
        _takers = takers;
        _sets = sets;
        _words = words;
        _masks = new ulong[width];
        ByCharacter = new byte[Listed];
    }

    /// <summary>Initializes a new instance of the <see cref="PatternKinds"/> class with the kinds of a table made ahead.</summary>
    /// <param name="takers">The different instructions that take a character.</param>
    /// <param name="sets">The sets they name.</param>
    /// <param name="words">Whether being part of a word counts.</param>
    /// <param name="listed">One more than the kind of each listed character.</param>
    /// <param name="masks">The mask of each kind.</param>
    internal PatternKinds(PatternStep[] takers, PatternSet[] sets, bool words, byte[] listed, ulong[] masks)
    {
        _takers = takers;
        _sets = sets;
        _words = words;
        _masks = masks;
        _count = masks.Length;
        _closed = true;
        ByCharacter = listed;
    }

    /// <summary>Gets one more than the kind of each listed character, or 0 for one not yet sorted.</summary>
    internal byte[] ByCharacter { get; }

    /// <summary>Gets the most kinds there is room for.</summary>
    internal int Width => _masks.Length;

    /// <summary>Gets the number of kinds found.</summary>
    internal int Count => Volatile.Read(ref _count);

    /// <summary>Gets the different instructions that take a character.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns>One of each.</returns>
    internal static PatternStep[] Takers(PatternStep[] steps)
    {
        var takers = new List<PatternStep>();
        foreach (var step in steps)
        {
            if (step.Op is PatternOp.Character or PatternOp.Set or PatternOp.Any && !takers.Contains(step))
            {
                takers.Add(step);
            }
        }

        return [.. takers];
    }

    /// <summary>Gets the mask of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The mask.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong Mask(int kind) => _masks[kind];

    /// <summary>Gets the kind of a character already sorted.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The kind, or -1 when it is not yet sorted.</returns>
    internal int Known(char character)
    {
        if (character < Listed)
        {
            return Volatile.Read(ref ByCharacter[character]) - 1;
        }

        var entry = _others is { } others ? others[character & (Remembered - 1)] : 0;
        return entry >> KindBits == character ? (int)(entry & ushort.MaxValue) - 1 : -1;
    }

    /// <summary>Sorts a character and keeps its kind.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The kind, or -1 when it would be one more than there is room for.</returns>
    internal int Sort(char character)
    {
        var mask = MaskOf(character);
        var kind = Array.IndexOf(_masks, mask, 0, _count);
        if (kind < 0)
        {
            if (_closed || _count == _masks.Length)
            {
                return -1;
            }

            kind = _count;
            _masks[kind] = mask;
            Volatile.Write(ref _count, kind + 1);
        }

        if (character < Listed)
        {
            Volatile.Write(ref ByCharacter[character], (byte)(kind + 1));
            return kind;
        }

        _others ??= new uint[Remembered];
        _others[character & (Remembered - 1)] = ((uint)character << KindBits) | (uint)(kind + 1);
        return kind;
    }

    /// <summary>Gets what the instructions make of a character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>A bit for each instruction that takes it, and <see cref="WordBit"/>.</returns>
    private ulong MaskOf(char character)
    {
        var mask = _words && PatternCharacters.IsWord(character) ? WordBit : 0UL;
        for (var i = 0; i < _takers.Length; i++)
        {
            if (PatternCharacters.Takes(_takers[i], _sets, character))
            {
                mask |= 1UL << i;
            }
        }

        return mask;
    }
}
