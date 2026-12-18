// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>The places a match is waiting at, preferred first, and the ones the next character leads to.</summary>
internal ref struct PatternThreads
{
    /// <summary>Which places are already among the next.</summary>
    private ulong _taken;

    /// <summary>Initializes a new instance of the <see cref="PatternThreads"/> struct.</summary>
    /// <param name="current">Room for every place.</param>
    /// <param name="next">As much room again.</param>
    internal PatternThreads(Span<byte> current, Span<byte> next)
    {
        Current = current;
        Next = next;
        End = -1;
    }

    /// <summary>Gets the places waiting now.</summary>
    internal Span<byte> Current { get; private set; }

    /// <summary>Gets the places found for after the next character.</summary>
    internal Span<byte> Next { get; private set; }

    /// <summary>Gets the number waiting now.</summary>
    internal int Count { get; private set; }

    /// <summary>Gets the number found so far.</summary>
    internal int Following { get; private set; }

    /// <summary>Gets where the preferred match found so far ends, or -1.</summary>
    internal int End { get; private set; }

    /// <summary>Gets a value indicating whether the places found are those already waiting.</summary>
    internal readonly bool Unchanged => Current.Slice(0, Count).SequenceEqual(Next.Slice(0, Following));

    /// <summary>Adds where a place leads.</summary>
    /// <param name="list">The places, preferred first.</param>
    /// <param name="at">The place in the text they are reached at.</param>
    /// <returns><see langword="false"/> at the end of a match, after which every way less preferred is dropped.</returns>
    internal bool Add(byte[] list, int at)
    {
        foreach (var place in list)
        {
            if (place == PatternFollows.Matched)
            {
                End = at;
                return false;
            }

            if ((_taken & (1UL << place)) != 0)
            {
                continue;
            }

            _taken |= 1UL << place;
            Next[Following] = place;
            Following++;
        }

        return true;
    }

    /// <summary>Notes that the preferred match now ends further on, its places unchanged.</summary>
    /// <param name="end">Where.</param>
    internal void Extend(int end) => End = end;

    /// <summary>Makes the places found the ones waiting.</summary>
    internal void Advance()
    {
        var spent = Current;
        Current = Next;
        Next = spent;
        Count = Following;
        Following = 0;
        _taken = 0;
    }
}
