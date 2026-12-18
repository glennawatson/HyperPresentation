// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>The room one match works in, cut from one rented array.</summary>
internal readonly ref struct PatternLists
{
    /// <summary>Initializes a new instance of the <see cref="PatternLists"/> struct.</summary>
    /// <param name="room">Cleared room for five times the instructions, and one more.</param>
    /// <param name="count">The number of instructions.</param>
    internal PatternLists(Span<int> room, int count)
    {
        Current = room.Slice(0, count);
        Next = room.Slice(count, count);
        Work = new(room.Slice(count * (1 + 1 + 1)), room.Slice(count + count, count));
    }

    /// <summary>Gets the list of the ways waiting now.</summary>
    internal Span<int> Current { get; }

    /// <summary>Gets the list of the ways for the next character.</summary>
    internal Span<int> Next { get; }

    /// <summary>Gets the stack and marks.</summary>
    internal PatternWork Work { get; }
}
