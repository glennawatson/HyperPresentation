// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>
/// Converts between the offsets AT-SPI counts, in Unicode characters, and the offsets into a .NET string, which count UTF-16 code units
/// and so count a character outside the basic multilingual plane twice. An offset before the text stays as it is, and an offset past the
/// end stays as far past the end.
/// </summary>
public static class AtSpiTextOffsets
{
    /// <summary>Counts the characters of a text.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The number of Unicode characters.</returns>
    public static int Count(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ToOffset(value, value.Length);
    }

    /// <summary>Converts an offset into the string to the offset AT-SPI counts.</summary>
    /// <param name="value">The text.</param>
    /// <param name="index">The offset in UTF-16 code units.</param>
    /// <returns>The offset in characters.</returns>
    public static int ToOffset(string value, int index)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (index <= 0)
        {
            return index;
        }

        var offset = index;
        var end = Math.Min(index, value.Length);
        for (var i = 1; i < end; i++)
        {
            if (char.IsSurrogatePair(value[i - 1], value[i]))
            {
                offset--;
            }
        }

        return offset;
    }

    /// <summary>Converts the offset AT-SPI counts to an offset into the string.</summary>
    /// <param name="value">The text.</param>
    /// <param name="offset">The offset in characters.</param>
    /// <returns>The offset in UTF-16 code units, which never falls between the two halves of one character inside the text.</returns>
    public static int ToIndex(string value, int offset)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (offset <= 0)
        {
            return offset;
        }

        var index = 0;
        var counted = 0;
        while (counted < offset && index < value.Length)
        {
            index += index + 1 < value.Length && char.IsSurrogatePair(value[index], value[index + 1]) ? 1 + 1 : 1;
            counted++;
        }

        return (int)Math.Min(int.MaxValue, index + (long)(offset - counted));
    }
}
