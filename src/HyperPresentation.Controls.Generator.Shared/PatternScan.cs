// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Core.Patterns;

/// <summary>The build tools' form of the library's scan, which netstandard2.0 has no vector search for.</summary>
internal sealed class PatternScan
{
    /// <summary>The characters of the set.</summary>
    private readonly string _characters;

    /// <summary>Initializes a new instance of the <see cref="PatternScan"/> class.</summary>
    /// <param name="characters">The characters.</param>
    private PatternScan(string characters) => _characters = characters;

    /// <summary>Makes a scan.</summary>
    /// <param name="characters">The characters of the set.</param>
    /// <returns>The scan.</returns>
    internal static PatternScan Of(string characters) => new(characters);

    /// <summary>Gets how many characters at the start of a text are of the set.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number.</returns>
    internal int Length(ReadOnlySpan<char> text)
    {
        var length = 0;
        while (length < text.Length && _characters.IndexOf(text[length]) >= 0)
        {
            length++;
        }

        return length;
    }
}
