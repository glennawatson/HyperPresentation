// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>Makes a different value for each field of a value from one generated number, so a swapped field shows.</summary>
/// <param name="seed">The generated number.</param>
internal sealed class FieldValues(ulong seed)
{
    /// <summary>The multiplier of the sequence.</summary>
    private const ulong Multiplier = 0x5851F42D4C957F2D;

    /// <summary>The bits dropped to make a smaller value from the well mixed top of the sequence.</summary>
    private const int Shift = 32;

    /// <summary>The number the last value came from.</summary>
    private ulong _state = seed;

    /// <summary>Tells whether every comparison holds.</summary>
    /// <param name="results">The comparisons.</param>
    /// <returns>Whether all are true.</returns>
    internal static bool All(params ReadOnlySpan<bool> results) => !results.Contains(false);

    /// <summary>Makes the next 64 bit value.</summary>
    /// <returns>The value.</returns>
    internal ulong ULong()
    {
        unchecked
        {
            _state = (_state * Multiplier) + 1;
        }

        return _state;
    }

    /// <summary>Makes the next unsigned value.</summary>
    /// <returns>The value.</returns>
    internal uint UInt() => (uint)(ULong() >> Shift);

    /// <summary>Makes the next signed value.</summary>
    /// <returns>The value.</returns>
    internal int Int() => unchecked((int)UInt());

    /// <summary>Makes the next signed 64 bit value.</summary>
    /// <returns>The value.</returns>
    internal long Long() => unchecked((long)ULong());

    /// <summary>Makes the next single precision value, which is finite.</summary>
    /// <returns>The value.</returns>
    internal float Float() => Int();

    /// <summary>Makes the next double precision value, which is finite.</summary>
    /// <returns>The value.</returns>
    internal double Double() => Long();

    /// <summary>Makes the next byte.</summary>
    /// <returns>The value.</returns>
    internal byte Byte() => unchecked((byte)UInt());

    /// <summary>Makes the next flag.</summary>
    /// <returns>The value.</returns>
    internal bool Bool() => (ULong() >> Shift & 1) != 0;

    /// <summary>Makes the next pointer sized value.</summary>
    /// <returns>The value.</returns>
    internal nint Pointer() => unchecked((nint)Long());

    /// <summary>Makes the next unsigned pointer sized value.</summary>
    /// <returns>The value.</returns>
    internal nuint UPointer() => unchecked((nuint)ULong());

    /// <summary>Makes the next text.</summary>
    /// <returns>The value.</returns>
    internal string Text() => ULong().ToString(System.Globalization.CultureInfo.InvariantCulture);
}
