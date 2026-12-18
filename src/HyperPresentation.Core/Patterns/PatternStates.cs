// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// The states found as a table is made, each once. A state is the instructions the last character led to, before any that
/// take no text are followed, together with what the anchors ask of the place: whether it is the start, and whether a word
/// character came before.
/// </summary>
internal sealed class PatternStates
{
    /// <summary>Stands for a state there is no room for.</summary>
    internal const int Full = -2;

    /// <summary>The most states.</summary>
    private readonly int _most;

    /// <summary>The instructions.</summary>
    private readonly PatternStep[] _steps;

    /// <summary>Whether the pattern asks about word boundaries.</summary>
    private readonly bool _words;

    /// <summary>Whether the pattern asks for the start.</summary>
    private readonly bool _starts;

    /// <summary>Each state.</summary>
    private readonly List<PatternState> _states = [];

    /// <summary>The state each description is.</summary>
    private readonly Dictionary<string, int> _known = [with(StringComparer.Ordinal)];

    /// <summary>Room for the instructions reached, used again for every walk.</summary>
    private readonly int[] _list;

    /// <summary>Room for the instructions still to follow.</summary>
    private readonly int[] _stack;

    /// <summary>The walk that last reached each instruction.</summary>
    private readonly int[] _seen;

    /// <summary>The number of walks made.</summary>
    private int _walks;

    /// <summary>Initializes a new instance of the <see cref="PatternStates"/> class.</summary>
    /// <param name="steps">The instructions.</param>
    /// <param name="words">Whether the pattern asks about word boundaries.</param>
    /// <param name="starts">Whether the pattern asks for the start.</param>
    /// <param name="most">The most states.</param>
    internal PatternStates(PatternStep[] steps, bool words, bool starts, int most)
    {
        _most = most;
        _steps = steps;
        _words = words;
        _starts = starts;
        _list = new int[steps.Length];
        _stack = new int[(steps.Length * (1 + 1)) + 1];
        _seen = new int[steps.Length];
    }

    /// <summary>Gets the number of states.</summary>
    internal int Count => _states.Count;

    /// <summary>Gets whether a match ends in a state when the text does.</summary>
    /// <param name="state">The state.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Accepts(int state) => _states[state].Accepts;

    /// <summary>Gets the instructions a state waits on when another character follows.</summary>
    /// <param name="state">The state.</param>
    /// <param name="beforeWord">Whether that character is part of a word.</param>
    /// <returns>The instructions, preferred first.</returns>
    internal int[] Waiting(int state, bool beforeWord)
    {
        var found = _states[state];
        var which = beforeWord ? 1 : 0;
        if (found.Waiting[which] is { } known)
        {
            return known;
        }

        var count = Reach(found.Seeds, new(0, found.AtStart, false, false, _words && found.AfterWord != beforeWord));
        var kept = new int[count];
        Array.Copy(_list, kept, count);
        found.Waiting[which] = kept;
        return kept;
    }

    /// <summary>Gets the state some instructions lead to, adding it when it is new.</summary>
    /// <param name="seeds">The instructions, preferred first.</param>
    /// <param name="atStart">Whether no character has been read.</param>
    /// <param name="afterWord">Whether the last character is part of a word.</param>
    /// <returns>The state, or <see cref="Full"/> for a new one there is no room for.</returns>
    internal int Add(List<int> seeds, bool atStart, bool afterWord)
    {
        atStart &= _starts;
        var key = $"{string.Join(",", seeds)}{(atStart ? "^" : string.Empty)}{(afterWord ? "w" : string.Empty)}";
        if (_known.TryGetValue(key, out var state))
        {
            return state;
        }

        if (_states.Count == _most)
        {
            return Full;
        }

        state = _states.Count;
        _known.Add(key, state);
        int[] kept = [.. seeds];
        var count = Reach(kept, new(0, atStart, true, false, _words && afterWord));
        _states.Add(new(kept, atStart, afterWord, Array.IndexOf(_list, _steps.Length - 1, 0, count) >= 0));
        return state;
    }

    /// <summary>Follows the instructions that take no text into the list, stopping at the first match.</summary>
    /// <param name="seeds">The instructions to start from.</param>
    /// <param name="place">The place; its visit number is set here.</param>
    /// <returns>The number reached that take a character or end a match.</returns>
    private int Reach(int[] seeds, PatternPlace place)
    {
        var work = new PatternWork(_stack, _seen);
        _walks++;
        var here = place with { Visit = _walks };
        var count = 0;
        foreach (var seed in seeds)
        {
            count = PatternClosure.Add(_steps, here, seed, _list, count, work);
        }

        var match = Array.IndexOf(_list, _steps.Length - 1, 0, count);
        return match < 0 ? count : match + 1;
    }
}
