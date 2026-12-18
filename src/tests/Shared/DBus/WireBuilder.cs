// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>
/// Builds D-Bus messages byte by byte in either byte order, apart from the client's writer, so the tests check the reader against bytes
/// they laid out themselves, and can build messages the writer never makes.
/// </summary>
[DebuggerDisplay("WireBuilder: {Length} bytes")]
internal sealed class WireBuilder
{
    /// <summary>The offset of the length of the header fields.</summary>
    private const int FieldsLengthOffset = 12;

    /// <summary>The bytes written.</summary>
    private readonly List<byte> _bytes = [];

    /// <summary>Whether numbers are written big-endian.</summary>
    private readonly bool _bigEndian;

    /// <summary>Where the body begins, once the header is ended.</summary>
    private int _bodyStart;

    /// <summary>Initializes a new instance of the <see cref="WireBuilder"/> class.</summary>
    /// <param name="bigEndian">Whether numbers are written big-endian.</param>
    internal WireBuilder(bool bigEndian) => _bigEndian = bigEndian;

    /// <summary>Gets the bytes written.</summary>
    internal int Length => _bytes.Count;

    /// <summary>Writes the fixed part of a header and starts the header fields.</summary>
    /// <param name="type">The kind of message.</param>
    /// <param name="flags">The header's flags.</param>
    /// <param name="serial">The serial.</param>
    internal void Header(DBusMessageType type, byte flags, uint serial)
    {
        Byte(_bigEndian ? DBusProtocol.BigEndian : DBusProtocol.LittleEndian);
        Byte((byte)type);
        Byte(flags);
        Byte(DBusProtocol.Version);
        UInt32(0);
        UInt32(serial);
        UInt32(0);
    }

    /// <summary>Writes a header field that holds a string, an object path or a signature.</summary>
    /// <param name="code">The field's code.</param>
    /// <param name="type">The signature of its value: <c>s</c>, <c>o</c> or <c>g</c>.</param>
    /// <param name="value">The value.</param>
    internal void Field(byte code, string type, string value)
    {
        Pad(DBusProtocol.StructAlignment);
        Byte(code);
        Signature(type);
        if (type == "g")
        {
            Signature(value);
            return;
        }

        String(value);
    }

    /// <summary>Writes a header field that holds an unsigned 32 bit number.</summary>
    /// <param name="code">The field's code.</param>
    /// <param name="value">The value.</param>
    internal void Field(byte code, uint value)
    {
        Pad(DBusProtocol.StructAlignment);
        Byte(code);
        Signature("u");
        UInt32(value);
    }

    /// <summary>Ends the header fields, filling in their length, and pads to where the body starts.</summary>
    internal void EndHeader()
    {
        Patch(FieldsLengthOffset, (uint)(_bytes.Count - DBusProtocol.FixedHeaderLength));
        Pad(DBusProtocol.StructAlignment);
        _bodyStart = _bytes.Count;
    }

    /// <summary>Writes a byte.</summary>
    /// <param name="value">The byte.</param>
    internal void Byte(byte value) => _bytes.Add(value);

    /// <summary>Writes an unsigned 16 bit number.</summary>
    /// <param name="value">The number.</param>
    internal void UInt16(ushort value)
    {
        Pad(sizeof(ushort));
        Span<byte> bytes = stackalloc byte[sizeof(ushort)];
        if (_bigEndian)
        {
            BinaryPrimitives.WriteUInt16BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, value);
        }

        _bytes.AddRange(bytes);
    }

    /// <summary>Writes an unsigned 32 bit number.</summary>
    /// <param name="value">The number.</param>
    internal void UInt32(uint value)
    {
        Pad(sizeof(uint));
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        Number(bytes, value);
        _bytes.AddRange(bytes);
    }

    /// <summary>Writes an unsigned 64 bit number.</summary>
    /// <param name="value">The number.</param>
    internal void UInt64(ulong value)
    {
        Pad(sizeof(ulong));
        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        if (_bigEndian)
        {
            BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        }
        else
        {
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, value);
        }

        _bytes.AddRange(bytes);
    }

    /// <summary>Writes a string: its length, its UTF-8 bytes and a terminating zero.</summary>
    /// <param name="value">The string.</param>
    internal void String(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        UInt32((uint)bytes.Length);
        _bytes.AddRange(bytes);
        Byte(0);
    }

    /// <summary>Writes a signature: its length in a byte, its characters and a terminating zero.</summary>
    /// <param name="value">The signature.</param>
    internal void Signature(string value)
    {
        Byte((byte)value.Length);
        _bytes.AddRange(Encoding.ASCII.GetBytes(value));
        Byte(0);
    }

    /// <summary>Starts an array: a place for its length, then the padding before its first item.</summary>
    /// <param name="itemAlignment">The alignment of its items.</param>
    /// <returns>Where its length is and where its items start.</returns>
    internal DBusArrayStart ArrayStart(int itemAlignment)
    {
        Pad(sizeof(uint));
        var lengthOffset = _bytes.Count;
        UInt32(0);
        Pad(itemAlignment);
        return new(lengthOffset, _bytes.Count);
    }

    /// <summary>Ends an array by filling in its length.</summary>
    /// <param name="start">Where it starts.</param>
    internal void ArrayEnd(DBusArrayStart start) => Patch(start.LengthOffset, (uint)(_bytes.Count - start.ItemsStart));

    /// <summary>Writes zeros up to the next multiple of an alignment.</summary>
    /// <param name="alignment">The alignment.</param>
    internal void Pad(int alignment)
    {
        while (_bytes.Count % alignment != 0)
        {
            _bytes.Add(0);
        }
    }

    /// <summary>Fills in the body's length and gives the message's bytes.</summary>
    /// <returns>The bytes.</returns>
    internal byte[] ToMessage()
    {
        Patch(DBusProtocol.BodyLengthOffset, (uint)(_bytes.Count - _bodyStart));
        return [.. _bytes];
    }

    /// <summary>Gives the bytes as they are, with no lengths filled in.</summary>
    /// <returns>The bytes.</returns>
    internal byte[] ToBytes() => [.. _bytes];

    /// <summary>Writes a 32 bit number into bytes in the builder's byte order.</summary>
    /// <param name="bytes">Where.</param>
    /// <param name="value">The number.</param>
    private void Number(Span<byte> bytes, uint value)
    {
        if (_bigEndian)
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
            return;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
    }

    /// <summary>Overwrites a 32 bit number already written.</summary>
    /// <param name="offset">Where it is.</param>
    /// <param name="value">The number.</param>
    private void Patch(int offset, uint value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        Number(bytes, value);
        for (var index = 0; index < bytes.Length; index++)
        {
            _bytes[offset + index] = bytes[index];
        }
    }
}
