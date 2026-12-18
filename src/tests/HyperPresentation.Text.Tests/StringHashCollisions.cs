// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Finds a different string with the same 32-bit FNV-1a hash as a given string, to ask a hash-based lookup about a string that is not equal.</summary>
public static class StringHashCollisions
{
    /// <summary>The start value of the hash.</summary>
    private const uint Offset = 2_166_136_261;

    /// <summary>The prime the hash multiplies by.</summary>
    private const uint Prime = 16_777_619;

    /// <summary>The number of characters at the end that are searched for.</summary>
    private const int SearchedCharacters = 3;

    /// <summary>The mask of the bits of a state a last character cannot change.</summary>
    private const uint HighBits = 0xFFFF0000;

    /// <summary>The number of characters a search tries at each of its two free places.</summary>
    private const int Choices = 0x10000;

    /// <summary>The number of rounds that make the inverse of the prime exact: each round doubles the correct low bits.</summary>
    private const int InverseRounds = 5;

    /// <summary>The number that two multiplications by the prime and by this give back the start of.</summary>
    private const uint TwoMinus = 2;

    /// <summary>Hashes a string the way a compiler hashes the cases of a string switch.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The hash.</returns>
    public static uint Hash(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var hash = Offset;
        foreach (var c in text)
        {
            hash = (c ^ hash) * Prime;
        }

        return hash;
    }

    /// <summary>Finds a string of the same length and the same hash that is not the text itself.</summary>
    /// <param name="text">The text, at least four characters long.</param>
    /// <returns>The string that collides with it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="text"/> is too short.</exception>
    /// <exception cref="InvalidOperationException">No colliding string was found, which cannot happen for any text of four characters or more.</exception>
    public static string Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length <= SearchedCharacters)
        {
            throw new ArgumentException("The text is too short to change.", nameof(text));
        }

        var prefix = $"{(char)(text[0] ^ 1)}{text[1..^SearchedCharacters]}";
        var start = Hash(prefix);
        var target = Hash(text) * Inverse();
        for (var first = 0; first < Choices; first++)
        {
            var afterFirst = (start ^ (uint)first) * Prime;
            for (var second = 0; second < Choices; second++)
            {
                var afterSecond = (afterFirst ^ (uint)second) * Prime;
                if ((afterSecond & HighBits) == (target & HighBits))
                {
                    return $"{prefix}{(char)first}{(char)second}{(char)(afterSecond ^ target)}";
                }
            }
        }

        throw new InvalidOperationException("No colliding string was found.");
    }

    /// <summary>Works out the number that undoes a multiplication by the prime, modulo 2 to the power 32.</summary>
    /// <returns>The inverse.</returns>
    private static uint Inverse()
    {
        var inverse = Prime;
        for (var round = 0; round < InverseRounds; round++)
        {
            inverse *= TwoMinus - (Prime * inverse);
        }

        return inverse;
    }
}
