// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// Writes one D-Bus message, header and body, little-endian into one buffer rented from <see cref="ArrayPool{T}"/>. Each value is
/// aligned from the start of the message, as the specification asks; the body starts on an 8 byte boundary, so that is also its
/// alignment from the body's start. The writer keeps its place inside itself, so it is passed by reference; a copy would lose what
/// is written.
/// </summary>
[System.Diagnostics.DebuggerDisplay("DBusMessageWriter: {_length} bytes")]
public ref struct DBusMessageWriter
{
    /// <summary>The bytes rented for a message before it grows.</summary>
    private const int InitialCapacity = 256;

    /// <summary>How many times larger the buffer gets each time it grows.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The bytes after a string and a signature: the terminating zero.</summary>
    private const int Terminator = 1;

    /// <summary>The signature of a variant that holds a string.</summary>
    private const string StringVariant = "s";

    /// <summary>The signature of a variant that holds a 32 bit number.</summary>
    private const string Int32Variant = "i";

    /// <summary>The signature of a variant that holds a floating point number.</summary>
    private const string DoubleVariant = "d";

    /// <summary>The signature of a variant that holds a boolean.</summary>
    private const string BoolVariant = "b";

    /// <summary>The signature of a variant that holds bytes.</summary>
    private const string BytesVariant = "ay";

    /// <summary>The signature of a header field that holds an object path.</summary>
    private const string ObjectPathField = "o";

    /// <summary>The signature of a header field that holds a 32 bit number.</summary>
    private const string UInt32Field = "u";

    /// <summary>The signature of a header field that holds a signature.</summary>
    private const string SignatureFieldType = "g";

    /// <summary>The rented buffer; empty once the message is made or the writer disposed.</summary>
    private byte[] _buffer;

    /// <summary>The bytes written.</summary>
    private int _length;

    /// <summary>Where the body begins.</summary>
    private int _bodyStart;

    /// <summary>Initializes a new instance of the <see cref="DBusMessageWriter"/> struct with the fixed part of a header.</summary>
    /// <param name="type">The kind of message.</param>
    /// <param name="flags">The header's flags.</param>
    private DBusMessageWriter(DBusMessageType type, byte flags)
    {
        _buffer = ArrayPool<byte>.Shared.Rent(InitialCapacity);
        _length = 0;
        _bodyStart = 0;
        WriteByte(DBusProtocol.LittleEndian);
        WriteByte((byte)type);
        WriteByte(flags);
        WriteByte(DBusProtocol.Version);

        // The body's length and the serial are filled in when the message is made and when it is sent.
        WriteUInt32(0);
        WriteUInt32(0);
    }

    /// <summary>Starts a call of a method.</summary>
    /// <param name="destination">The bus name the call goes to, or <see langword="null"/> for none.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/> when there are none.</param>
    /// <returns>The writer, ready for the arguments.</returns>
    public static DBusMessageWriter MethodCall(string? destination, string path, string interfaceName, string member, string? signature)
    {
        var writer = new DBusMessageWriter(DBusMessageType.MethodCall, 0);
        var fields = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        writer.WriteField(DBusProtocol.PathField, ObjectPathField, path);
        writer.WriteField(DBusProtocol.InterfaceField, StringVariant, interfaceName);
        writer.WriteField(DBusProtocol.MemberField, StringVariant, member);
        writer.WriteField(DBusProtocol.DestinationField, StringVariant, destination);
        writer.WriteSignatureField(signature);
        writer.EndHeader(fields);
        return writer;
    }

    /// <summary>Starts a signal.</summary>
    /// <param name="path">The object path the signal comes from.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The signal's name.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/> when there are none.</param>
    /// <returns>The writer, ready for the arguments.</returns>
    public static DBusMessageWriter Signal(string path, string interfaceName, string member, string? signature)
    {
        var writer = new DBusMessageWriter(DBusMessageType.Signal, DBusProtocol.NoReplyExpected);
        var fields = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        writer.WriteField(DBusProtocol.PathField, ObjectPathField, path);
        writer.WriteField(DBusProtocol.InterfaceField, StringVariant, interfaceName);
        writer.WriteField(DBusProtocol.MemberField, StringVariant, member);
        writer.WriteSignatureField(signature);
        writer.EndHeader(fields);
        return writer;
    }

    /// <summary>Starts the reply to a call that succeeded.</summary>
    /// <param name="call">The call answered.</param>
    /// <param name="signature">The signature of the results, or <see langword="null"/> when there are none.</param>
    /// <returns>The writer, ready for the results.</returns>
    public static DBusMessageWriter Reply(DBusMessage call, string? signature)
    {
        ArgumentNullException.ThrowIfNull(call);
        var writer = new DBusMessageWriter(DBusMessageType.MethodReturn, DBusProtocol.NoReplyExpected);
        var fields = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        writer.WriteReplyFields(call);
        writer.WriteSignatureField(signature);
        writer.EndHeader(fields);
        return writer;
    }

    /// <summary>Starts and writes the reply to a call that failed.</summary>
    /// <param name="call">The call answered.</param>
    /// <param name="errorName">The name of the error.</param>
    /// <param name="text">What went wrong, for people to read.</param>
    /// <returns>The writer, with the message written.</returns>
    public static DBusMessageWriter Error(DBusMessage call, string errorName, string text)
    {
        ArgumentNullException.ThrowIfNull(call);
        var writer = new DBusMessageWriter(DBusMessageType.Error, DBusProtocol.NoReplyExpected);
        var fields = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        writer.WriteField(DBusProtocol.ErrorNameField, StringVariant, errorName);
        writer.WriteReplyFields(call);
        writer.WriteSignatureField(DBusProtocol.StringSignature);
        writer.EndHeader(fields);
        writer.WriteString(text);
        return writer;
    }

    /// <summary>Returns the buffer unless the message was made from it.</summary>
    public void Dispose()
    {
        if (_buffer.Length > 0)
        {
            ArrayPool<byte>.Shared.Return(_buffer);
        }

        _buffer = [];
        _length = 0;
    }

    /// <summary>Fills in the body's length and hands the buffer to the message.</summary>
    /// <returns>The message, which returns the buffer once sent.</returns>
    public DBusOutgoingMessage CreateMessage()
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(DBusProtocol.BodyLengthOffset), (uint)(_length - _bodyStart));
        var message = new DBusOutgoingMessage(_buffer, _length);
        _buffer = [];
        _length = 0;
        return message;
    }

    /// <summary>Writes a byte.</summary>
    /// <param name="value">The byte.</param>
    public void WriteByte(byte value)
    {
        Reserve(1);
        _buffer[_length] = value;
        _length++;
    }

    /// <summary>Writes a boolean, which D-Bus carries as a 32 bit number.</summary>
    /// <param name="value">The boolean.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteBool(bool value) => WriteUInt32(value ? 1U : 0U);

    /// <summary>Writes a signed 16 bit number.</summary>
    /// <param name="value">The number.</param>
    public void WriteInt16(short value)
    {
        Align(DBusProtocol.ShortAlignment);
        Reserve(sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(_length), value);
        _length += sizeof(short);
    }

    /// <summary>Writes a signed 32 bit number.</summary>
    /// <param name="value">The number.</param>
    public void WriteInt32(int value)
    {
        Align(DBusProtocol.IntAlignment);
        Reserve(sizeof(int));
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.AsSpan(_length), value);
        _length += sizeof(int);
    }

    /// <summary>Writes an unsigned 32 bit number.</summary>
    /// <param name="value">The number.</param>
    public void WriteUInt32(uint value)
    {
        Align(DBusProtocol.IntAlignment);
        Reserve(sizeof(uint));
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_length), value);
        _length += sizeof(uint);
    }

    /// <summary>Writes a double.</summary>
    /// <param name="value">The number.</param>
    public void WriteDouble(double value)
    {
        Align(DBusProtocol.StructAlignment);
        Reserve(sizeof(double));
        BinaryPrimitives.WriteDoubleLittleEndian(_buffer.AsSpan(_length), value);
        _length += sizeof(double);
    }

    /// <summary>Writes a string: its length in UTF-8 bytes, the bytes and a terminating zero.</summary>
    /// <param name="value">The string.</param>
    public void WriteString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Align(DBusProtocol.IntAlignment);
        var count = Encoding.UTF8.GetByteCount(value);
        Reserve(sizeof(uint) + count + Terminator);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_length), (uint)count);
        _length += sizeof(uint);
        _length += Encoding.UTF8.GetBytes(value, _buffer.AsSpan(_length));
        _buffer[_length] = 0;
        _length += Terminator;
    }

    /// <summary>Writes a string already in UTF-8.</summary>
    /// <param name="value">The string's bytes.</param>
    public void WriteString(ReadOnlySpan<byte> value)
    {
        Align(DBusProtocol.IntAlignment);
        Reserve(sizeof(uint) + value.Length + Terminator);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_length), (uint)value.Length);
        _length += sizeof(uint);
        value.CopyTo(_buffer.AsSpan(_length));
        _length += value.Length;
        _buffer[_length] = 0;
        _length += Terminator;
    }

    /// <summary>Writes an object path, which D-Bus carries as a string.</summary>
    /// <param name="path">The path.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteObjectPath(string path) => WriteString(path);

    /// <summary>Writes a signature: its length in one byte, its ASCII characters and a terminating zero.</summary>
    /// <param name="signature">The signature.</param>
    public void WriteSignature(string signature)
    {
        ArgumentNullException.ThrowIfNull(signature);
        Reserve(1 + signature.Length + Terminator);
        _buffer[_length] = (byte)signature.Length;
        _length++;
        _length += Encoding.ASCII.GetBytes(signature, _buffer.AsSpan(_length));
        _buffer[_length] = 0;
        _length += Terminator;
    }

    /// <summary>Writes a variant that holds a string.</summary>
    /// <param name="value">The string.</param>
    public void WriteVariantString(string value)
    {
        WriteSignature(StringVariant);
        WriteString(value);
    }

    /// <summary>Writes a variant that holds a signed 32 bit number.</summary>
    /// <param name="value">The number.</param>
    public void WriteVariantInt32(int value)
    {
        WriteSignature(Int32Variant);
        WriteInt32(value);
    }

    /// <summary>Writes a variant that holds a floating point number.</summary>
    /// <param name="value">The number.</param>
    public void WriteVariantDouble(double value)
    {
        WriteSignature(DoubleVariant);
        WriteDouble(value);
    }

    /// <summary>Writes a variant that holds a boolean.</summary>
    /// <param name="value">The boolean.</param>
    public void WriteVariantBool(bool value)
    {
        WriteSignature(BoolVariant);
        WriteBool(value);
    }

    /// <summary>Writes a variant that holds an array of bytes.</summary>
    /// <param name="value">The bytes.</param>
    public void WriteVariantBytes(ReadOnlySpan<byte> value)
    {
        WriteSignature(BytesVariant);
        var start = WriteArrayStart(1);
        Reserve(value.Length);
        value.CopyTo(_buffer.AsSpan(_length));
        _length += value.Length;
        WriteArrayEnd(start);
    }

    /// <summary>Writes an array of unsigned 32 bit numbers.</summary>
    /// <param name="values">The numbers.</param>
    public void WriteUInt32Array(ReadOnlySpan<uint> values)
    {
        var start = WriteArrayStart(DBusProtocol.IntAlignment);
        foreach (var value in values)
        {
            WriteUInt32(value);
        }

        WriteArrayEnd(start);
    }

    /// <summary>Writes an array of strings.</summary>
    /// <param name="values">The strings.</param>
    public void WriteStringArray(IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var start = WriteArrayStart(DBusProtocol.IntAlignment);
        for (var index = 0; index < values.Count; index++)
        {
            WriteString(values[index]);
        }

        WriteArrayEnd(start);
    }

    /// <summary>Starts a structure, which begins on an 8 byte boundary.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteStructureStart() => Align(DBusProtocol.StructAlignment);

    /// <summary>Starts an array: a place for its length, then the padding that aligns its first item.</summary>
    /// <param name="itemAlignment">The alignment of the array's items.</param>
    /// <returns>Where the array begins, for <see cref="WriteArrayEnd"/>.</returns>
    public DBusArrayStart WriteArrayStart(int itemAlignment)
    {
        Align(DBusProtocol.IntAlignment);
        var lengthOffset = _length;
        WriteUInt32(0);
        Align(itemAlignment);
        return new(lengthOffset, _length);
    }

    /// <summary>Ends an array by filling in its length, which counts its items and not the padding before the first.</summary>
    /// <param name="start">Where the array begins.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteArrayEnd(DBusArrayStart start) =>
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(start.LengthOffset), (uint)(_length - start.ItemsStart));

    /// <summary>Starts a dictionary, an array of entries.</summary>
    /// <returns>Where the dictionary begins.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DBusArrayStart WriteDictionaryStart() => WriteArrayStart(DBusProtocol.StructAlignment);

    /// <summary>Starts an entry of a dictionary, which begins on an 8 byte boundary as a structure does.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDictionaryEntryStart() => WriteStructureStart();

    /// <summary>Ends a dictionary.</summary>
    /// <param name="start">Where the dictionary begins.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDictionaryEnd(DBusArrayStart start) => WriteArrayEnd(start);

    /// <summary>Writes the fields every reply has: the serial it answers and, when known, the caller as its destination.</summary>
    /// <param name="call">The call answered.</param>
    private void WriteReplyFields(DBusMessage call)
    {
        WriteStructureStart();
        WriteByte(DBusProtocol.ReplySerialField);
        WriteSignature(UInt32Field);
        WriteUInt32(call.Serial);
        WriteField(DBusProtocol.DestinationField, StringVariant, call.Sender);
    }

    /// <summary>Writes a header field that holds a string or an object path, unless it has no value.</summary>
    /// <param name="code">The field's code.</param>
    /// <param name="type">The signature of its value.</param>
    /// <param name="value">The value, or <see langword="null"/> to leave the field out.</param>
    private void WriteField(byte code, string type, string? value)
    {
        if (value is null)
        {
            return;
        }

        WriteStructureStart();
        WriteByte(code);
        WriteSignature(type);
        WriteString(value);
    }

    /// <summary>Writes the header field that holds the body's signature, unless the body is empty.</summary>
    /// <param name="signature">The signature, or <see langword="null"/> or empty for an empty body.</param>
    private void WriteSignatureField(string? signature)
    {
        if (string.IsNullOrEmpty(signature))
        {
            return;
        }

        WriteStructureStart();
        WriteByte(DBusProtocol.SignatureField);
        WriteSignature(SignatureFieldType);
        WriteSignature(signature);
    }

    /// <summary>Ends the header fields and pads to the 8 byte boundary the body starts on.</summary>
    /// <param name="fields">Where the fields begin.</param>
    private void EndHeader(DBusArrayStart fields)
    {
        WriteArrayEnd(fields);
        Align(DBusProtocol.StructAlignment);
        _bodyStart = _length;
    }

    /// <summary>Writes zeros up to the next multiple of an alignment.</summary>
    /// <param name="alignment">The alignment, a power of two.</param>
    private void Align(int alignment)
    {
        var padding = DBusAlignment.Padding(_length, alignment);
        Reserve(padding);
        _buffer.AsSpan(_length, padding).Clear();
        _length += padding;
    }

    /// <summary>Makes room for more bytes, renting a larger buffer and returning the old one when the message outgrows it.</summary>
    /// <param name="count">The bytes about to be written.</param>
    private void Reserve(int count)
    {
        var needed = _length + count;
        if (needed <= _buffer.Length)
        {
            return;
        }

        var larger = ArrayPool<byte>.Shared.Rent(Math.Max(needed, _buffer.Length * GrowthFactor));
        _buffer.AsSpan(0, _length).CopyTo(larger);
        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = larger;
    }
}
