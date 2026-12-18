// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Patterns;

/// <summary>Where the reading of one pattern has got to.</summary>
internal sealed class PatternReading
{
    /// <summary>Initializes a new instance of the <see cref="PatternReading"/> class.</summary>
    /// <param name="text">The pattern.</param>
    /// <param name="limits">The limits.</param>
    internal PatternReading(string text, PatternLimits limits)
    {
        Text = text;
        Limits = limits;
        Frames.Add(new());
    }

    /// <summary>Gets the pattern.</summary>
    internal string Text { get; }

    /// <summary>Gets the limits.</summary>
    internal PatternLimits Limits { get; }

    /// <summary>Gets or sets the place of the next character.</summary>
    internal int Position { get; set; }

    /// <summary>Gets the groups open, the whole pattern first.</summary>
    internal List<PatternFrame> Frames { get; } = [];

    /// <summary>Gets the sets the instructions name.</summary>
    internal List<PatternSet> Sets { get; } = [];

    /// <summary>Gets why the pattern cannot be used, or empty while it can.</summary>
    internal string Problem { get; private set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether a repetition that prefers fewer times has been read.</summary>
    internal bool HasLazy { get; set; }

    /// <summary>Gets or sets a value indicating whether a word boundary has been read.</summary>
    internal bool HasBoundary { get; set; }

    /// <summary>Gets or sets a value indicating whether a repetition has been read.</summary>
    internal bool HasRepeat { get; set; }

    /// <summary>Gets or sets a value indicating whether a <c>\B</c> has been read.</summary>
    internal bool HasNonBoundary { get; set; }

    /// <summary>Gets the group being read.</summary>
    internal PatternFrame Frame => Frames[Frames.Count - 1];

    /// <summary>Gets whether there is more to read and nothing has gone wrong.</summary>
    internal bool More => Problem.Length == 0 && Position < Text.Length;

    /// <summary>Records the first thing that stops the pattern being used.</summary>
    /// <param name="problem">What it is, completing "the pattern ...".</param>
    internal void Fail(string problem) => Problem = Problem.Length == 0 ? problem : Problem;

    /// <summary>Takes the next character.</summary>
    /// <returns>The character, or <c>\0</c> past the end.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal char Take()
    {
        var next = Peek();
        Position++;
        return next;
    }

    /// <summary>Looks at the next character.</summary>
    /// <returns>The character, or <c>\0</c> past the end.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal char Peek() => Position < Text.Length ? Text[Position] : '\0';

    /// <summary>Takes the next character when it is the one given.</summary>
    /// <param name="wanted">The character.</param>
    /// <returns><see langword="true"/> when it was taken.</returns>
    internal bool TryTake(char wanted)
    {
        if (Peek() != wanted)
        {
            return false;
        }

        Position++;
        return true;
    }
}
