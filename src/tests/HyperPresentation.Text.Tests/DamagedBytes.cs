// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Text.Tests;

/// <summary>Damages valid bytes made by an independent builder, so a fuzz test gets past the first checks of a reader.</summary>
public static class DamagedBytes
{
    /// <summary>The most bytes changed.</summary>
    private const int MostChanges = 3;

    /// <summary>The largest number a position or a cut is drawn from before it is reduced to the bytes held.</summary>
    private const int Reach = 4_096;

    /// <summary>Makes a generator of the bytes of the valid generator, with a few bytes changed and the end cut off now and then.</summary>
    /// <param name="valid">The generator of the valid bytes.</param>
    /// <returns>The generator of damaged bytes.</returns>
    public static Gen<byte[]> Of(Gen<byte[]> valid)
    {
        ArgumentNullException.ThrowIfNull(valid);
        var positions = Gen.Int[0, Reach].Array[0, MostChanges];
        var values = Gen.Byte.Array[MostChanges];
        var cut = Gen.Frequency((1, Gen.Const(-1)), (1, Gen.Int[0, Reach]));
        return Gen.Select(valid, positions, values, cut, Apply);
    }

    /// <summary>Changes bytes of a copy and cuts it short.</summary>
    /// <param name="bytes">The valid bytes.</param>
    /// <param name="positions">Where to change, each reduced to a position inside the bytes.</param>
    /// <param name="values">What to change them to, one for each position.</param>
    /// <param name="cut">The length to cut to, reduced to a length the bytes allow, or a negative number to keep them all.</param>
    /// <returns>The damaged copy.</returns>
    public static byte[] Apply(byte[] bytes, int[] positions, byte[] values, int cut)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(values);
        var copy = (byte[])bytes.Clone();
        if (copy.Length == 0)
        {
            return copy;
        }

        for (var i = 0; i < positions.Length && i < values.Length; i++)
        {
            copy[positions[i] % copy.Length] = values[i];
        }

        return cut < 0 ? copy : copy[..(cut % (copy.Length + 1))];
    }
}
