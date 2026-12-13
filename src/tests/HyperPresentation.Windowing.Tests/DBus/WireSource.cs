// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>
/// Hands out the numbers CsCheck generated for a value, one after another and round again, so every part of a written value comes from
/// the generator and shrinks with it.
/// </summary>
[DebuggerDisplay("WireSource: {_next} of {_numbers.Length}")]
internal sealed class WireSource
{
    /// <summary>The generated numbers.</summary>
    private readonly ulong[] _numbers;

    /// <summary>The place of the next number.</summary>
    private int _next;

    /// <summary>Initializes a new instance of the <see cref="WireSource"/> class.</summary>
    /// <param name="numbers">The generated numbers; at least one.</param>
    internal WireSource(ulong[] numbers) => _numbers = numbers;

    /// <summary>Gives the next number.</summary>
    /// <returns>The number.</returns>
    internal ulong Next()
    {
        var number = _numbers[_next];
        _next = (_next + 1) % _numbers.Length;
        return number;
    }

    /// <summary>Gives the next number below a bound.</summary>
    /// <param name="bound">The bound.</param>
    /// <returns>The number.</returns>
    internal int Below(int bound) => (int)(Next() % (ulong)bound);
}
