// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// For each instruction that takes a character, where it leads, preferred first: worked out when first needed and kept. The
/// instructions are numbered as places, so a character's whole effect on them is one mask. Threads may share it, since two
/// that work out the same thing get the same answer.
/// </summary>
[DebuggerDisplay("PatternFollows: {Start} places")]
internal sealed class PatternFollows
{
    /// <summary>The place that stands for the end of a match.</summary>
    internal const byte Matched = 63;

    /// <summary>The bit of a variant for a word starting or ending at the place.</summary>
    internal const int AtBoundary = 1;

    /// <summary>The bit of a variant for the place being the end of the value.</summary>
    internal const int AtEnd = 2;

    /// <summary>The variants of a place in a text that anchors tell apart.</summary>
    private const int Variants = 4;

    /// <summary>The characters whose masks are kept.</summary>
    private const int Ascii = 128;

    /// <summary>The mark of a mask that is known, above every place.</summary>
    private const ulong Known = 1UL << 63;

    /// <summary>The room taken for each instruction: a list, a mark and twice on the stack.</summary>
    private const int RoomPerStep = 4;

    /// <summary>The instructions.</summary>
    private readonly PatternStep[] _steps;

    /// <summary>The sets they name.</summary>
    private readonly PatternSet[] _sets;

    /// <summary>The instruction at each place.</summary>
    private readonly int[] _places;

    /// <summary>The place of each instruction that takes a character or ends a match.</summary>
    private readonly byte[] _placeOf;

    /// <summary>The list of each place in each variant, then of the start.</summary>
    private readonly byte[]?[] _lists;

    /// <summary>The mask of each ASCII character already met, made when a long value first asks.</summary>
    private ulong[]? _ascii;

    /// <summary>Initializes a new instance of the <see cref="PatternFollows"/> class.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="sets">The sets they name.</param>
    /// <param name="places">The instruction at each place.</param>
    private PatternFollows(PatternStep[] steps, PatternSet[] sets, int[] places)
    {
        _steps = steps;
        _sets = sets;
        _places = places;
        _placeOf = new byte[steps.Length];
        _placeOf.AsSpan().Fill(Matched);
        for (var place = 0; place < places.Length; place++)
        {
            _placeOf[places[place]] = (byte)place;
        }

        _lists = new byte[]?[(places.Length + 1) * Variants];
        foreach (var step in steps)
        {
            Boundaries |= step.Op == PatternOp.Anchor && (PatternAnchor)step.Value is PatternAnchor.Boundary or PatternAnchor.NotBoundary;
        }
    }

    /// <summary>Gets the number of places, which is also the place that stands for the start.</summary>
    internal int Start => _places.Length;

    /// <summary>Gets a value indicating whether the pattern asks about word boundaries.</summary>
    internal bool Boundaries { get; }

    /// <summary>Numbers a pattern's places.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The lists to fill, or <see langword="null"/> for a pattern with more places than a mask has bits.</returns>
    internal static PatternFollows? Create(TextPattern pattern)
    {
        Span<int> places = stackalloc int[Matched];
        var count = 0;
        for (var i = 0; i < pattern.Steps.Length; i++)
        {
            if (pattern.Steps[i].Op is not (PatternOp.Character or PatternOp.Set or PatternOp.Any))
            {
                continue;
            }

            if (count == Matched)
            {
                return null;
            }

            places[count] = i;
            count++;
        }

        return new(pattern.Steps, pattern.Sets, places.Slice(0, count).ToArray());
    }

    /// <summary>Gets the places that take a character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>A bit for each, with a mark that keeps the mask from being 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong Mask(char character) =>
        KnownMask(character) is var known and not 0 ? known : Sort(character);

    /// <summary>Gets the mask of an ASCII character only if it is already known.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The mask, or 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong KnownMask(char character) =>
        character < Ascii && Volatile.Read(ref _ascii) is { } ascii ? Volatile.Read(ref ascii[character]) : 0;

    /// <summary>
    /// Gets which of some places take a character, testing only those: cheaper than a whole mask for a value too short to
    /// repay keeping one.
    /// </summary>
    /// <param name="places">The places asked about.</param>
    /// <param name="character">The character.</param>
    /// <returns>A bit for each that takes it.</returns>
    internal ulong Among(ReadOnlySpan<byte> places, char character)
    {
        var mask = 0UL;
        foreach (var place in places)
        {
            if (PatternCharacters.Takes(_steps[_places[place]], _sets, character))
            {
                mask |= 1UL << place;
            }
        }

        return mask;
    }

    /// <summary>Gets where a place leads.</summary>
    /// <param name="place">The place, or <see cref="Start"/>.</param>
    /// <param name="variant">What anchors are told of the place in the text.</param>
    /// <returns>Places, preferred first; <see cref="Matched"/> comes last when there, as what would follow it is dropped.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte[] Leads(int place, int variant) =>
        Volatile.Read(ref _lists[(place * Variants) + variant]) ?? Walk(place, variant);

    /// <summary>Works out a character's mask.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The mask.</returns>
    private ulong Sort(char character)
    {
        var mask = Known;
        PatternStep tested = default;
        var takes = false;
        for (var place = 0; place < _places.Length; place++)
        {
            // A repeat writes the same instruction over and over, which answers once.
            var step = _steps[_places[place]];
            if (place == 0 || step != tested)
            {
                tested = step;
                takes = PatternCharacters.Takes(step, _sets, character);
            }

            mask |= takes ? 1UL << place : 0;
        }

        if (character < Ascii)
        {
            var ascii = Volatile.Read(ref _ascii) ?? Masks();
            Volatile.Write(ref ascii[character], mask);
        }

        return mask;
    }

    /// <summary>Makes the kept masks, once for all threads.</summary>
    /// <returns>The masks.</returns>
    private ulong[] Masks()
    {
        var made = new ulong[Ascii];
        return Interlocked.CompareExchange(ref _ascii, made, null) ?? made;
    }

    /// <summary>Works out where a place leads and keeps it.</summary>
    /// <param name="place">The place.</param>
    /// <param name="variant">What anchors are told.</param>
    /// <returns>The list.</returns>
    private byte[] Walk(int place, int variant)
    {
        var count = _steps.Length;
        var rented = ArrayPool<int>.Shared.Rent(count * RoomPerStep);
        try
        {
            var room = rented.AsSpan(0, count * RoomPerStep);
            room.Clear();
            var found = room.Slice(0, count);
            var work = new PatternWork(room.Slice(count, count + count), room.Slice(count * (1 + 1 + 1), count));
            var from = place == Start ? 0 : _places[place] + 1;
            var reached = new PatternPlace(1, place == Start, (variant & AtEnd) != 0, false, (variant & AtBoundary) != 0);
            var length = PatternClosure.Add(_steps, reached, from, found, 0, work);
            var list = Numbered(found.Slice(0, length));
            Volatile.Write(ref _lists[(place * Variants) + variant], list);
            return list;
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rented);
        }
    }

    /// <summary>Gives instructions their places, up to the end of a match.</summary>
    /// <param name="found">The instructions, preferred first.</param>
    /// <returns>The places.</returns>
    private byte[] Numbered(ReadOnlySpan<int> found)
    {
        var length = 0;
        while (length < found.Length && _placeOf[found[length]] != Matched)
        {
            length++;
        }

        var list = new byte[Math.Min(length + 1, found.Length)];
        for (var i = 0; i < list.Length; i++)
        {
            list[i] = _placeOf[found[i]];
        }

        return list;
    }
}
