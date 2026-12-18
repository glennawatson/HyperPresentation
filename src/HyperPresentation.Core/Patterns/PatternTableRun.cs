// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>Matches by a state table, reading each character once.</summary>
internal static class PatternTableRun
{
    /// <summary>The characters between counts of the steps.</summary>
    private const int Block = 1024;

    /// <summary>The characters of a run read one by one before the vector scan is worth starting.</summary>
    private const int Near = 16;

    /// <summary>The characters a scan looks for.</summary>
    private const int Ascii = 128;

    /// <summary>Stands for a character the table does not cover.</summary>
    private const int Uncovered = -2;

    /// <summary>Matches a value.</summary>
    /// <param name="table">The table.</param>
    /// <param name="value">The value.</param>
    /// <param name="budget">The steps and time left.</param>
    /// <param name="result">The result.</param>
    /// <returns><see langword="false"/> when the value has a character the table does not cover.</returns>
    internal static bool TryRun(PatternTable table, ReadOnlySpan<char> value, ref PatternBudget budget, out PatternResult result)
    {
        var row = 0;
        var at = 0;
        while (at < value.Length && row >= 0)
        {
            var stop = Walk(table, value, at, Math.Min(value.Length, at + Block), ref row, ref budget);

            // A short value is done long before any limit, so only a long one is counted, its passed over runs with it.
            if (value.Length >= Block && !budget.Spend(stop - at))
            {
                result = new(PatternOutcome.NotChecked, budget.Reason);
                return true;
            }

            at = stop;
        }

        result = row >= 0 && table.Rows.Accepts[row / table.Kinds.Width] ? PatternResult.Matched : PatternResult.NotMatched;
        return row != Uncovered;
    }

    /// <summary>Reads part of a value.</summary>
    /// <param name="table">The table.</param>
    /// <param name="value">The value.</param>
    /// <param name="at">The first character to read.</param>
    /// <param name="stop">Where to stop, which a run may pass.</param>
    /// <param name="row">The state, or a negative number when reading cannot go on: <see cref="Uncovered"/>, or -1 for no match.</param>
    /// <param name="budget">What the match may still add to the table.</param>
    /// <returns>Where reading got to.</returns>
    private static int Walk(PatternTable table, ReadOnlySpan<char> value, int at, int stop, ref int row, ref PatternBudget budget)
    {
        var listed = table.Kinds.ByCharacter;
        var next = table.Rows.Next;
        var state = row;
        var i = at;
        while (i < stop && state >= 0)
        {
            var character = value[i];
            var kind = character < listed.Length ? Volatile.Read(ref listed[character]) - 1 : -1;
            kind = kind < 0 ? table.KindOf(character) : kind;
            var entry = kind < 0 ? PatternTable.Unknown : Volatile.Read(ref next[state + kind]);
            if (entry == PatternTable.Unknown)
            {
                entry = Added(table, state, kind, character, ref budget);
                next = table.Rows.Next;
            }

            var following = entry == PatternTable.Unknown ? Uncovered : entry - PatternTable.RowBase;
            i++;

            // Once a state keeps itself, the rest of its run is passed over.
            if (following == state)
            {
                i = Stay(table, value, i, state);
                next = table.Rows.Next;
            }

            state = following;
        }

        row = state;
        return i;
    }

    /// <summary>Works out an entry the table does not yet have.</summary>
    /// <param name="table">The table.</param>
    /// <param name="row">The state's row.</param>
    /// <param name="kind">The character's kind, or -1 when it has none.</param>
    /// <param name="character">The character.</param>
    /// <param name="budget">What the match may still add.</param>
    /// <returns>The entry, or <see cref="PatternTable.Unknown"/>.</returns>
    private static int Added(PatternTable table, int row, int kind, char character, ref PatternBudget budget) =>
        kind < 0 ? PatternTable.Unknown : table.Extend(row, character, ref budget);

    /// <summary>Passes over the characters that keep a state as it is: a few one by one, then many at once.</summary>
    /// <param name="table">The table.</param>
    /// <param name="value">The value.</param>
    /// <param name="at">The first character not yet read.</param>
    /// <param name="state">The state.</param>
    /// <returns>The first character that does not keep the state.</returns>
    private static int Stay(PatternTable table, ReadOnlySpan<char> value, int at, int state)
    {
        var i = at + Keeping(table, value.Slice(at, Math.Min(Near, value.Length - at)), state);
        while (i == at + Near && i < value.Length)
        {
            if (value[i] < Ascii && Scan(table, state) is { } run)
            {
                i += run.Length(value.Slice(i));
            }

            at = i;
            i += Keeping(table, value.Slice(i, Math.Min(Near, value.Length - i)), state);
        }

        return i;
    }

    /// <summary>Gets a state's scan, making it the first time a run is long enough to repay it.</summary>
    /// <param name="table">The table.</param>
    /// <param name="state">The state's row.</param>
    /// <returns>The scan, or <see langword="null"/>.</returns>
    private static PatternScan? Scan(PatternTable table, int state) => table.Rows.Scans[state / table.Kinds.Width] ?? table.ScanFor(state);

    /// <summary>
    /// Counts the characters at the start of a text already known to keep a state as it is. The arrays are held for the whole
    /// count: one that has been replaced meanwhile still says only what is true.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="text">The text.</param>
    /// <param name="state">The state.</param>
    /// <returns>The number.</returns>
    private static int Keeping(PatternTable table, ReadOnlySpan<char> text, int state)
    {
        var listed = table.Kinds.ByCharacter;
        var next = table.Rows.Next;
        var own = state + PatternTable.RowBase;
        var i = 0;
        while (i < text.Length)
        {
            var character = text[i];
            var kind = character < listed.Length ? listed[character] - 1 : table.Kinds.Known(character);
            if (kind < 0 || next[state + kind] != own)
            {
                break;
            }

            i++;
        }

        return i;
    }
}
