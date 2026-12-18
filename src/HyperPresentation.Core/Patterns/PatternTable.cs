// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// The states a pattern can be in, each made when a value first needs it, so no match pays for more than it reads. A state is
/// named by the place of its row, and the first is at 0. Threads read it freely; one at a time may add to it, and another
/// that needs what is missing meanwhile follows the instructions instead.
/// </summary>
[DebuggerDisplay("PatternTable: {Kinds.Count} kinds")]
internal sealed class PatternTable
{
    /// <summary>The entry of a way not yet worked out.</summary>
    internal const int Unknown = 0;

    /// <summary>What an entry adds to a row, so that 0 is unknown and 1 is no match.</summary>
    internal const int RowBase = 2;

    /// <summary>The entry of a way no match can follow.</summary>
    private const int NoMatch = 1;

    /// <summary>The most kinds of character.</summary>
    private const int MostWidth = 64;

    /// <summary>The most different instructions that take a character, one bit of a mask each but the word's.</summary>
    private const int MostTakers = 63;

    /// <summary>The most entries the rows hold.</summary>
    private const int MostCells = 32_768;

    /// <summary>The most states.</summary>
    private const int MostStates = 1024;

    /// <summary>The states there is room for at first.</summary>
    private const int FirstStates = 4;

    /// <summary>The characters a scan looks for.</summary>
    private const int Ascii = 128;

    /// <summary>The instructions.</summary>
    private readonly PatternStep[] _steps;

    /// <summary>The sets they name.</summary>
    private readonly PatternSet[] _sets;

    /// <summary>Whether the pattern asks about word boundaries.</summary>
    private readonly bool _words;

    /// <summary>The states, or <see langword="null"/> for a table made ahead, which has all of them.</summary>
    private readonly PatternStates? _states;

    /// <summary>The arrays now in use.</summary>
    private PatternRows _rows;

    /// <summary>1 while a thread is adding to the table.</summary>
    private int _claimed;

    /// <summary>Initializes a new instance of the <see cref="PatternTable"/> class holding only its first state.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="takers">The different instructions that take a character.</param>
    private PatternTable(TextPattern pattern, PatternStep[] takers)
    {
        _steps = pattern.Steps;
        _sets = pattern.Sets;
        _words = AsksBoundaries(_steps);
        var width = Math.Min(MostWidth, (takers.Length * (1 + 1)) + 1 + 1);
        Kinds = new(takers, _sets, _words, width);
        _states = new(_steps, _words, Asks(_steps, PatternAnchor.Start), Math.Min(MostStates, MostCells / width));
        _ = _states.Add([0], true, false);
        _rows = new(new int[FirstStates * width], new bool[FirstStates], new PatternScan?[FirstStates]);
        _rows.Accepts[0] = _states.Accepts(0);
    }

    /// <summary>Initializes a new instance of the <see cref="PatternTable"/> class from a table made ahead.</summary>
    /// <param name="made">The table.</param>
    private PatternTable(PrebuiltPattern made)
    {
        _steps = made.Steps;
        _sets = made.Sets;
        _words = AsksBoundaries(_steps);
        Kinds = new(PatternKinds.Takers(_steps), _sets, _words, made.Kinds, made.Masks);
        _rows = new(made.Next, made.Accepts, new PatternScan?[made.Accepts.Length]);
    }

    /// <summary>Gets the kinds of character.</summary>
    internal PatternKinds Kinds { get; }

    /// <summary>Gets the arrays to read; they are read again after adding to the table.</summary>
    internal PatternRows Rows => Volatile.Read(ref _rows);

    /// <summary>Makes a table that holds only the start.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The table, or <see langword="null"/> for a pattern that tells more characters apart than a table can.</returns>
    internal static PatternTable? Create(TextPattern pattern)
    {
        var takers = PatternKinds.Takers(pattern.Steps);
        return takers.Length > MostTakers ? null : new(pattern, takers);
    }

    /// <summary>Takes up a table made ahead.</summary>
    /// <param name="made">The table as written.</param>
    /// <returns>A table ready to read.</returns>
    internal static PatternTable Import(PrebuiltPattern made) => new(made);

    /// <summary>Gets the kind of a character, sorting it now if no thread is adding to the table.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The kind, or -1 when it cannot be had.</returns>
    internal int KindOf(char character)
    {
        var kind = Kinds.Known(character);
        if (kind >= 0 || !Claim())
        {
            return kind;
        }

        try
        {
            return Kinds.Sort(character);
        }
        finally
        {
            Release();
        }
    }

    /// <summary>Works out where a character leads from a state, while the match may still add to the table.</summary>
    /// <param name="row">The state's row.</param>
    /// <param name="character">The character, whose kind is known.</param>
    /// <param name="budget">What the match may still add.</param>
    /// <returns>The entry, or <see cref="Unknown"/> when it may not be worked out now.</returns>
    internal int Extend(int row, char character, ref PatternBudget budget)
    {
        if (_states is null || !budget.MayExtend() || !Claim())
        {
            return Unknown;
        }

        try
        {
            return Fill(row, Kinds.Known(character), character);
        }
        finally
        {
            Release();
        }
    }

    /// <summary>Makes the scan that skips the characters keeping a state as it is.</summary>
    /// <param name="row">The state's row.</param>
    /// <returns>The scan, or <see langword="null"/> when another thread is adding to the table or nothing keeps the state.</returns>
    internal PatternScan? ScanFor(int row)
    {
        if (!Claim())
        {
            return null;
        }

        try
        {
            var same = new StringBuilder();
            for (var character = 0; character < Ascii; character++)
            {
                var kind = Kinds.Known((char)character);
                kind = kind < 0 ? Kinds.Sort((char)character) : kind;
                if (kind >= 0 && Fill(row, kind, (char)character) == row + RowBase)
                {
                    _ = same.Append((char)character);
                }
            }

            var scan = same.Length == 0 ? null : PatternScan.Of(same.ToString());
            _rows.Scans[row / Kinds.Width] = scan;
            return scan;
        }
        finally
        {
            Release();
        }
    }

    /// <summary>Makes every state, for a table to be written ahead.</summary>
    /// <param name="token">Cancels the work.</param>
    /// <returns>The table in its written form, or <see langword="null"/> when it has too many states or kinds.</returns>
    internal PrebuiltPattern? Complete(CancellationToken token)
    {
        for (var state = 0; state < _states!.Count; state++)
        {
            token.ThrowIfCancellationRequested();
            for (var character = 0; character < PatternKinds.Listed; character++)
            {
                var kind = Kinds.Known((char)character);
                kind = kind < 0 ? Kinds.Sort((char)character) : kind;
                if (kind < 0 || Fill(state * Kinds.Width, kind, (char)character) == Unknown)
                {
                    return null;
                }
            }
        }

        return Written(_states.Count, Kinds.Count);
    }

    /// <summary>Takes the table's claim, which only its holder may add to the table under.</summary>
    /// <returns><see langword="true"/> when no other thread holds it.</returns>
    internal bool Claim() => Interlocked.CompareExchange(ref _claimed, 1, 0) == 0;

    /// <summary>Gives up the claim.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Release() => Volatile.Write(ref _claimed, 0);

    /// <summary>Gets whether a pattern has an anchor of a kind.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="anchor">The kind.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private static bool Asks(PatternStep[] steps, PatternAnchor anchor)
    {
        foreach (var step in steps)
        {
            if (step.Op == PatternOp.Anchor && step.Value == (int)anchor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a pattern asks about word boundaries.</summary>
    /// <param name="steps">The instructions.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool AsksBoundaries(PatternStep[] steps) => Asks(steps, PatternAnchor.Boundary) || Asks(steps, PatternAnchor.NotBoundary);

    /// <summary>Packs the states into rows as wide as the kinds found.</summary>
    /// <param name="count">The number of states.</param>
    /// <param name="width">The number of kinds.</param>
    /// <returns>The written form.</returns>
    private PrebuiltPattern Written(int count, int width)
    {
        var next = new int[count * width];
        var masks = new ulong[width];
        for (var state = 0; state < count; state++)
        {
            for (var kind = 0; kind < width; kind++)
            {
                var entry = _rows.Next[(state * Kinds.Width) + kind];
                next[(state * width) + kind] = entry == NoMatch ? NoMatch : ((entry - RowBase) / Kinds.Width * width) + RowBase;
                masks[kind] = Kinds.Mask(kind);
            }
        }

        var accepts = new bool[count];
        Array.Copy(_rows.Accepts, accepts, count);
        return new(_steps, _sets, Kinds.ByCharacter, masks, next, accepts);
    }

    /// <summary>Gets an entry, working it out if it is unknown. The caller holds the claim.</summary>
    /// <param name="row">The state's row.</param>
    /// <param name="kind">The character's kind.</param>
    /// <param name="character">A character of that kind.</param>
    /// <returns>The entry, or <see cref="Unknown"/> when there is no room for the state it leads to.</returns>
    private int Fill(int row, int kind, char character)
    {
        var entry = _rows.Next[row + kind];
        if (entry != Unknown)
        {
            return entry;
        }

        var following = Follow(row / Kinds.Width, character);
        if (following == PatternStates.Full)
        {
            return Unknown;
        }

        entry = following < 0 ? NoMatch : (following * Kinds.Width) + RowBase;
        if (following >= 0)
        {
            Room(following);
        }

        Volatile.Write(ref _rows.Next[row + kind], entry);
        return entry;
    }

    /// <summary>Gets the state a character leads to.</summary>
    /// <param name="state">The state.</param>
    /// <param name="character">The character.</param>
    /// <returns>The state, -1 when no instruction takes the character, or <see cref="PatternStates.Full"/>.</returns>
    private int Follow(int state, char character)
    {
        var word = _words && PatternCharacters.IsWord(character);
        var seeds = new List<int>();
        foreach (var at in _states!.Waiting(state, word))
        {
            if (PatternCharacters.Takes(_steps[at], _sets, character))
            {
                seeds.Add(at + 1);
            }
        }

        return seeds.Count == 0 ? -1 : _states.Add(seeds, false, word);
    }

    /// <summary>Makes room for a state and notes whether a match ends in it, before any entry leads there.</summary>
    /// <param name="state">The state.</param>
    private void Room(int state)
    {
        var rows = _rows;
        if (state >= rows.Accepts.Length)
        {
            var states = rows.Accepts.Length * (1 + 1);
            var next = new int[states * Kinds.Width];
            var accepts = new bool[states];
            var scans = new PatternScan?[states];
            Array.Copy(rows.Next, next, rows.Next.Length);
            Array.Copy(rows.Accepts, accepts, rows.Accepts.Length);
            Array.Copy(rows.Scans, scans, rows.Scans.Length);
            rows = new(next, accepts, scans);
        }

        rows.Accepts[state] = _states!.Accepts(state);
        Volatile.Write(ref _rows, rows);
    }
}
