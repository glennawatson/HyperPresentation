// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// Reads the values of one received D-Bus message in either byte order, aligning each from the start of the message. A value that
/// runs past the end of the message, or a signature that names no type, throws <see cref="InvalidDataException"/>. The reader keeps
/// its place inside itself, so it is passed by reference.
/// </summary>
[System.Diagnostics.DebuggerDisplay("DBusMessageReader: at {_position}")]
public ref struct DBusMessageReader
{
    /// <summary>The deepest variants may nest, from the specification.</summary>
    private const int MaxVariantDepth = 64;

    /// <summary>The number of ASCII codes, the only characters a signature holds.</summary>
    private const int AsciiCount = 128;

    /// <summary>The bytes after a string and a signature: the terminating zero.</summary>
    private const int Terminator = 1;

    /// <summary>The longest signature the specification allows.</summary>
    private const int LongestSignature = 255;

    /// <summary>The size of each fixed-size type, by its signature code; zero for every other code.</summary>
    private static readonly byte[] FixedSizes = FixedSizeTable();

    /// <summary>The alignment of each type, by its signature code; zero for a code that names no type.</summary>
    private static readonly byte[] Alignments = AlignmentTable();

    /// <summary>The whole message.</summary>
    private readonly ReadOnlySpan<byte> _message;

    /// <summary>Whether the message's numbers are big-endian.</summary>
    private readonly bool _bigEndian;

    /// <summary>The place of the next value, from the start of the message.</summary>
    private int _position;

    /// <summary>How deep the variant being passed over is.</summary>
    private int _variantDepth;

    /// <summary>Initializes a new instance of the <see cref="DBusMessageReader"/> struct.</summary>
    /// <param name="message">The whole message, so alignment counts from its start.</param>
    /// <param name="position">Where reading begins.</param>
    /// <param name="bigEndian">Whether the message's numbers are big-endian.</param>
    public DBusMessageReader(ReadOnlySpan<byte> message, int position, bool bigEndian)
    {
        _message = message;
        _position = position;
        _bigEndian = bigEndian;
        _variantDepth = 0;
    }

    /// <summary>Gets the place of the next value, from the start of the message.</summary>
    public readonly int Position => _position;

    /// <summary>Moves to the start of a structure or dictionary entry, which begins on an 8 byte boundary.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AlignStruct() => Align(DBusProtocol.StructAlignment);

    /// <summary>Reads a byte.</summary>
    /// <returns>The byte.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadByte() => Take(1)[0];

    /// <summary>Reads a boolean, which D-Bus carries as a 32 bit number.</summary>
    /// <returns>The boolean.</returns>
    public bool ReadBool() => ReadUInt32() != 0;

    /// <summary>Reads a signed 16 bit number.</summary>
    /// <returns>The number.</returns>
    public short ReadInt16()
    {
        Align(DBusProtocol.ShortAlignment);
        var bytes = Take(sizeof(short));
        return _bigEndian ? BinaryPrimitives.ReadInt16BigEndian(bytes) : BinaryPrimitives.ReadInt16LittleEndian(bytes);
    }

    /// <summary>Reads a signed 32 bit number.</summary>
    /// <returns>The number.</returns>
    public int ReadInt32()
    {
        Align(DBusProtocol.IntAlignment);
        var bytes = Take(sizeof(int));
        return _bigEndian ? BinaryPrimitives.ReadInt32BigEndian(bytes) : BinaryPrimitives.ReadInt32LittleEndian(bytes);
    }

    /// <summary>Reads an unsigned 32 bit number.</summary>
    /// <returns>The number.</returns>
    public uint ReadUInt32()
    {
        Align(DBusProtocol.IntAlignment);
        var bytes = Take(sizeof(uint));
        return _bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(bytes) : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
    }

    /// <summary>Reads a double.</summary>
    /// <returns>The number.</returns>
    public double ReadDouble()
    {
        Align(DBusProtocol.StructAlignment);
        var bytes = Take(sizeof(double));
        return _bigEndian ? BinaryPrimitives.ReadDoubleBigEndian(bytes) : BinaryPrimitives.ReadDoubleLittleEndian(bytes);
    }

    /// <summary>Reads a string.</summary>
    /// <returns>The string.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ReadString() => Encoding.UTF8.GetString(ReadStringUtf8());

    /// <summary>Reads an object path, which D-Bus carries as a string.</summary>
    /// <returns>The path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ReadObjectPath() => ReadString();

    /// <summary>Reads a signature.</summary>
    /// <returns>The signature.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string ReadSignature() => Encoding.ASCII.GetString(ReadSignatureUtf8());

    /// <summary>Reads a string or an object path as the bytes the message holds, without the terminating zero.</summary>
    /// <returns>The UTF-8 bytes, which are part of the message.</returns>
    /// <exception cref="InvalidDataException">The string has no terminating zero.</exception>
    public ReadOnlySpan<byte> ReadStringUtf8()
    {
        var length = ReadLength();
        var bytes = Take(length + Terminator);
        return bytes[^1] == 0 ? bytes[..^1] : throw new InvalidDataException("A string has no terminating zero.");
    }

    /// <summary>Reads a signature as the bytes the message holds, without the terminating zero.</summary>
    /// <returns>The bytes, which are part of the message.</returns>
    /// <exception cref="InvalidDataException">The signature has no terminating zero.</exception>
    public ReadOnlySpan<byte> ReadSignatureUtf8()
    {
        var length = ReadByte();
        var bytes = Take(length + Terminator);
        return bytes[^1] == 0 ? bytes[..^1] : throw new InvalidDataException("A signature has no terminating zero.");
    }

    /// <summary>Reads the start of an array and moves to its first item.</summary>
    /// <param name="itemAlignment">The alignment of the array's items.</param>
    /// <returns>Where the array ends, for <see cref="HasNext"/>.</returns>
    /// <exception cref="InvalidDataException">The array runs past the end of the message.</exception>
    public int ReadArrayStart(int itemAlignment)
    {
        var length = ReadLength();
        Align(itemAlignment);
        var end = _position + length;
        return end <= _message.Length ? end : throw new InvalidDataException("An array runs past the end of the message.");
    }

    /// <summary>Reads the start of a dictionary, an array of entries.</summary>
    /// <returns>Where the dictionary ends.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadDictionaryStart() => ReadArrayStart(DBusProtocol.StructAlignment);

    /// <summary>Gets whether an array has another item.</summary>
    /// <param name="end">Where the array ends.</param>
    /// <returns><see langword="true"/> while there are items left.</returns>
    public readonly bool HasNext(int end) => _position < end;

    /// <summary>Reads a variant that must hold a boolean.</summary>
    /// <returns>The boolean.</returns>
    /// <exception cref="InvalidDataException">The variant holds another type.</exception>
    public bool ReadVariantBool() =>
        ReadSignatureUtf8().SequenceEqual("b"u8) ? ReadBool() : throw new InvalidDataException("The variant does not hold a boolean.");

    /// <summary>Reads a variant that must hold a floating point number.</summary>
    /// <returns>The number.</returns>
    /// <exception cref="InvalidDataException">The variant holds another type.</exception>
    public double ReadVariantDouble() =>
        ReadSignatureUtf8().SequenceEqual("d"u8) ? ReadDouble() : throw new InvalidDataException("The variant does not hold a floating point number.");

    /// <summary>Passes over one value of a type, whatever it holds.</summary>
    /// <param name="signature">The value's signature: exactly one complete type.</param>
    /// <exception cref="InvalidDataException">The signature is not one type, or the value runs past the end of the message.</exception>
    public void SkipValue(string signature)
    {
        ArgumentNullException.ThrowIfNull(signature);
        if (signature.Length > LongestSignature)
        {
            throw new InvalidDataException("The signature is longer than any signature.");
        }

        // A character that is not ASCII becomes '?', which names no type.
        Span<byte> bytes = stackalloc byte[LongestSignature];
        SkipValue(bytes[..Encoding.ASCII.GetBytes(signature, bytes)]);
    }

    /// <summary>Passes over one value of a type, whatever it holds.</summary>
    /// <param name="signature">The value's signature as bytes: exactly one complete type.</param>
    /// <exception cref="InvalidDataException">The signature is not one type, or the value runs past the end of the message.</exception>
    public void SkipValue(scoped ReadOnlySpan<byte> signature)
    {
        var index = 0;
        SkipType(signature, ref index);
        if (index != signature.Length)
        {
            throw new InvalidDataException($"The signature \"{Text(signature)}\" is not one type.");
        }
    }

    /// <summary>Finds where the type that starts at a place in a signature ends.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">Where the type starts.</param>
    /// <returns>The place after it.</returns>
    private static int EndOfType(ReadOnlySpan<byte> signature, int index)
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
    private static char Code(ReadOnlySpan<byte> signature, int index) =>
        index < signature.Length && signature[index] < AsciiCount
            ? (char)signature[index]
            : throw new InvalidDataException($"The signature \"{Text(signature)}\" ends inside a type.");

    /// <summary>Writes a signature for an error message.</summary>
    /// <param name="signature">The signature.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Text(ReadOnlySpan<byte> signature) => Encoding.ASCII.GetString(signature);

    /// <summary>Builds the table of the size of each fixed-size type.</summary>
    /// <returns>The table.</returns>
    private static byte[] FixedSizeTable()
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
    private static byte[] AlignmentTable()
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

    /// <summary>Passes over the value of the type that starts at a place in a signature.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">Where the type starts; moved past it.</param>
    private void SkipType(scoped ReadOnlySpan<byte> signature, ref int index)
    {
        var code = Code(signature, index);
        index++;
        var size = FixedSizes[code];
        if (size == 0)
        {
            SkipVariable(code, signature, ref index);
            return;
        }

        Align(size);
        _ = Take(size);
    }

    /// <summary>Passes over a value whose size is written in it.</summary>
    /// <param name="code">The type's code.</param>
    /// <param name="signature">The signature.</param>
    /// <param name="index">The place after the code; moved past the type.</param>
    /// <exception cref="InvalidDataException">The code names no type.</exception>
    private void SkipVariable(char code, scoped ReadOnlySpan<byte> signature, ref int index)
    {
        switch (code)
        {
            case 's' or 'o':
            {
                _ = ReadStringUtf8();
                break;
            }

            case 'g':
            {
                _ = ReadSignatureUtf8();
                break;
            }

            case 'v':
            {
                SkipVariant();
                break;
            }

            case 'a':
            {
                SkipArray(signature, ref index);
                break;
            }

            // A dictionary entry is only ever an array's item, and arrays are passed over by their length, so one on its own is bad data.
            case '(':
            {
                SkipStructure(signature, ref index);
                break;
            }

            default:
            {
                throw new InvalidDataException($"'{code}' is not a D-Bus type.");
            }
        }
    }

    /// <summary>Passes over a variant: its signature, then its value.</summary>
    /// <exception cref="InvalidDataException">Variants nest deeper than the specification allows.</exception>
    private void SkipVariant()
    {
        _variantDepth++;
        if (_variantDepth > MaxVariantDepth)
        {
            throw new InvalidDataException("Variants nest too deep.");
        }

        SkipValue(ReadSignatureUtf8());
        _variantDepth--;
    }

    /// <summary>Passes over an array, whose length says where it ends.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">The place of the item type; moved past it.</param>
    /// <exception cref="InvalidDataException">The item type names no type.</exception>
    private void SkipArray(scoped ReadOnlySpan<byte> signature, ref int index)
    {
        var alignment = Alignments[Code(signature, index)];
        if (alignment == 0)
        {
            throw new InvalidDataException($"The signature \"{Text(signature)}\" has an array of no type.");
        }

        _position = ReadArrayStart(alignment);
        index = EndOfType(signature, index);
    }

    /// <summary>Passes over a structure, one member after another.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="index">The place of the first member; moved past the closing bracket.</param>
    private void SkipStructure(scoped ReadOnlySpan<byte> signature, ref int index)
    {
        AlignStruct();
        while (Code(signature, index) != ')')
        {
            SkipType(signature, ref index);
        }

        index++;
    }

    /// <summary>Reads the length of a string or an array, which must fit in the message.</summary>
    /// <returns>The length.</returns>
    /// <exception cref="InvalidDataException">The length is longer than any message.</exception>
    private int ReadLength()
    {
        var length = ReadUInt32();
        return length <= DBusProtocol.MaxMessageLength ? (int)length : throw new InvalidDataException("A length is longer than any message.");
    }

    /// <summary>Moves to the next multiple of an alignment.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <exception cref="InvalidDataException">The message ends before it.</exception>
    private void Align(int alignment)
    {
        var aligned = DBusAlignment.Align(_position, alignment);
        _position = aligned <= _message.Length ? aligned : throw new InvalidDataException("The message ends early.");
    }

    /// <summary>Takes the next bytes.</summary>
    /// <param name="count">How many.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="InvalidDataException">The message ends before them.</exception>
    private ReadOnlySpan<byte> Take(int count)
    {
        if (count > _message.Length - _position)
        {
            throw new InvalidDataException("The message ends early.");
        }

        var bytes = _message.Slice(_position, count);
        _position += count;
        return bytes;
    }
}
