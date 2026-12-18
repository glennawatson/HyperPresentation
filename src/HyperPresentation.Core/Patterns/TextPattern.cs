// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// A compiled pattern: its instructions and what is known of it in advance. Its meaning does not change and the table it
/// keeps for itself is made once, so threads may share it.
/// </summary>
[DebuggerDisplay("TextPattern: {Steps.Length} instructions {Problem}")]
public sealed class TextPattern
{
    /// <summary>The use on which a table is made: a value matched once is not worth one.</summary>
    private const int UsesBeforeTable = 2;

    /// <summary>The table, once it is made.</summary>
    private PatternTable? _table;

    /// <summary>The places of the instructions, once asked for.</summary>
    private PatternFollows? _follows;

    /// <summary>The uses counted until the table is made.</summary>
    private int _uses;

    /// <summary>Initializes a new instance of the <see cref="TextPattern"/> class.</summary>
    /// <param name="problem">Why it cannot be matched, or empty.</param>
    /// <param name="steps">The instructions.</param>
    /// <param name="sets">The sets they name.</param>
    internal TextPattern(string problem, PatternStep[] steps, PatternSet[] sets)
    {
        Problem = problem;
        Steps = steps;
        Sets = sets;
    }

    /// <summary>Gets why the pattern cannot be matched, completing "the pattern ...", or empty when it can.</summary>
    public string Problem { get; }

    /// <summary>Gets the instructions.</summary>
    internal PatternStep[] Steps { get; }

    /// <summary>Gets the sets the instructions name.</summary>
    internal PatternSet[] Sets { get; }

    /// <summary>Gets or sets the fewest characters a match has.</summary>
    internal int Shortest { get; set; }

    /// <summary>Gets or sets the most characters a match has.</summary>
    internal int Longest { get; set; } = int.MaxValue;

    /// <summary>Gets or sets the only values a choice of words takes whole; empty for any other pattern.</summary>
    internal ReadOnlyMemory<string> Words { get; set; }

    /// <summary>Gets or sets what every match begins with.</summary>
    internal string Start { get; set; } = string.Empty;

    /// <summary>Gets or sets what every match ends with.</summary>
    internal string End { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether an anchor holds before a last line feed, which the table does not see.</summary>
    internal bool HasLineEndAnchor { get; set; }

    /// <summary>Takes up a pattern compiled ahead, which the source generator writes: nothing is compiled when it runs.</summary>
    /// <param name="made">The pattern as written.</param>
    /// <returns>A pattern ready to match.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static TextPattern FromPrebuilt(PrebuiltPattern made)
    {
        var pattern = new TextPattern(string.Empty, made.Steps, made.Sets);
        PatternAnalysis.Apply(pattern);
        pattern._table = PatternTable.Import(made);
        pattern._uses = UsesBeforeTable;
        return pattern;
    }

    /// <summary>
    /// Gets the state table for a match. The second use starts it and matches without it, so that no one use pays both to
    /// start a table and to fill it; it grows as later values are matched.
    /// </summary>
    /// <returns>The table, or <see langword="null"/> when this match has none.</returns>
    internal PatternTable? TableFor()
    {
        if (Volatile.Read(ref _uses) >= UsesBeforeTable || Interlocked.Increment(ref _uses) != UsesBeforeTable)
        {
            return Volatile.Read(ref _table);
        }

        Volatile.Write(ref _table, PatternTable.Create(this));
        return null;
    }

    /// <summary>Gets the places of the instructions, numbering them the first time.</summary>
    /// <returns>The places, or <see langword="null"/> for a pattern with too many.</returns>
    internal PatternFollows? Follows()
    {
        if (Volatile.Read(ref _follows) is { } known)
        {
            return known;
        }

        var follows = PatternFollows.Create(this);
        Volatile.Write(ref _follows, follows);
        return follows;
    }

    /// <summary>Makes the pattern follow its instructions from now on, as one too large for a table does.</summary>
    internal void UseNoTable()
    {
        Volatile.Write(ref _uses, UsesBeforeTable);
        Volatile.Write(ref _table, null);
    }
}
