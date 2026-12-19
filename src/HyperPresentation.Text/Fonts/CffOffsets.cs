// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>Reads the offsets of a CFF font.</summary>
internal static class CffOffsets
{
    /// <summary>Reads a declared length or offset without accepting a negative value.</summary>
    /// <param name="reader">The operand reader.</param>
    /// <param name="index">The operand index.</param>
    /// <returns>The nonnegative integer.</returns>
    /// <exception cref="FontFormatException">The declared length or offset is negative.</exception>
    internal static int ReadOffset(ref CffDictReader reader, int index)
    {
        var value = reader.GetInt(index);
        if (value < 0)
        {
            throw new FontFormatException("The CFF dictionary length or offset is negative.");
        }

        return value;
    }
}
