// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Patterns;

/// <summary>
/// Measures how far a text goes on with characters of one set, many at a time. The build tools, which run on an older runtime,
/// compile a plain loop of the same shape in its place.
/// </summary>
internal sealed class PatternScan
{
    /// <summary>The characters.</summary>
    private readonly SearchValues<char> _values;

    /// <summary>Initializes a new instance of the <see cref="PatternScan"/> class.</summary>
    /// <param name="values">The characters.</param>
    private PatternScan(SearchValues<char> values) => _values = values;

    /// <summary>Makes a scan.</summary>
    /// <param name="characters">The characters of the set.</param>
    /// <returns>The scan.</returns>
    internal static PatternScan Of(string characters) => new(SearchValues.Create(characters));

    /// <summary>Gets how many characters at the start of a text are of the set.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int Length(ReadOnlySpan<char> text)
    {
        var stop = text.IndexOfAnyExcept(_values);
        return stop < 0 ? text.Length : stop;
    }
}
