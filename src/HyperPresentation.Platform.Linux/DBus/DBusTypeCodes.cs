// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Reads D-Bus signatures, and gives the size and alignment of each type.</summary>
internal static class DBusTypeCodes
{
    /// <summary>The number of ASCII codes, the only characters a signature holds.</summary>
    private const int AsciiCount = 128;

    /// <summary>Finds where the type that starts at a place in a signature ends.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">Where the type starts.</param>
    /// <returns>The place after it.</returns>
    internal static int EndOfType(ReadOnlySpan<byte> signature, int index)
    {
        var code = Code(signature, index);
        index++;
        if (code == 'a')
        {
            return EndOfType(signature, index);
        }

        if (code is not ('(' or '{'))
        {
            return index;
        }

        while (Code(signature, index) is not (')' or '}'))
        {
            index = EndOfType(signature, index);
        }

        return index + 1;
    }

    /// <summary>Gets the code at a place in a signature.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">The place.</param>
    /// <returns>The code.</returns>
    /// <exception cref="InvalidDataException">The signature ends there, or the character is not ASCII.</exception>
    internal static char Code(ReadOnlySpan<byte> signature, int index) =>
        index < signature.Length && signature[index] < AsciiCount
            ? (char)signature[index]
            : throw new InvalidDataException($"The signature \"{Text(signature)}\" ends inside a type.");

    /// <summary>Writes a signature for an error message.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Text(ReadOnlySpan<byte> signature) => Encoding.ASCII.GetString(signature);

    /// <summary>Builds the table of the size of each fixed-size type.</summary>
    /// <returns>The table.</returns>
    internal static byte[] FixedSizeTable()
    {
        var sizes = new byte[AsciiCount];
        sizes['y'] = sizeof(byte);
        sizes['n'] = sizeof(short);
        sizes['q'] = sizeof(ushort);
        sizes['b'] = sizeof(uint);
        sizes['i'] = sizeof(int);
        sizes['u'] = sizeof(uint);
        sizes['h'] = sizeof(uint);
        sizes['x'] = sizeof(long);
        sizes['t'] = sizeof(ulong);
        sizes['d'] = sizeof(double);
        return sizes;
    }

    /// <summary>Builds the table of the alignment of each type.</summary>
    /// <returns>The table.</returns>
    internal static byte[] AlignmentTable()
    {
        var alignments = FixedSizeTable();
        alignments['s'] = DBusProtocol.IntAlignment;
        alignments['o'] = DBusProtocol.IntAlignment;
        alignments['a'] = DBusProtocol.IntAlignment;
        alignments['g'] = sizeof(byte);
        alignments['v'] = sizeof(byte);
        alignments['('] = DBusProtocol.StructAlignment;
        alignments['{'] = DBusProtocol.StructAlignment;
        return alignments;
    }
}
