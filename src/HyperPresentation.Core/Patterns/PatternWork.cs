// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>The room a walk of the instructions works in.</summary>
internal readonly ref struct PatternWork
{
    /// <summary>Initializes a new instance of the <see cref="PatternWork"/> struct.</summary>
    /// <param name="stack">Room for twice the instructions.</param>
    /// <param name="seen">A cleared mark for each instruction.</param>
    internal PatternWork(Span<int> stack, Span<int> seen)
    {
        Stack = stack;
        Seen = seen;
    }

    /// <summary>Gets the instructions still to follow.</summary>
    internal Span<int> Stack { get; }

    /// <summary>Gets the visit that last reached each instruction.</summary>
    internal Span<int> Seen { get; }
}
