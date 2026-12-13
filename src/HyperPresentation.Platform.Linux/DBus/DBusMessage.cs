// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// A message received from the bus, in a buffer rented for it, with its header read. Whoever is handed the message disposes it, which
/// returns the buffer; its body is read before that.
/// </summary>
[DebuggerDisplay("DBusMessage: {Type} {Interface}.{Member}")]
internal sealed class DBusMessage : IDisposable
{
    /// <summary>The rented buffer; empty once returned.</summary>
    private byte[] _buffer;

    /// <summary>Initializes a new instance of the <see cref="DBusMessage"/> class.</summary>
    /// <param name="buffer">The rented buffer, which the message now owns.</param>
    /// <param name="length">The bytes of the message.</param>
    private DBusMessage(byte[] buffer, int length)
    {
        _buffer = buffer;
        Length = length;
        BigEndian = buffer[0] == DBusProtocol.BigEndian;
        Type = (DBusMessageType)buffer[1];
        Flags = buffer[2];
    }

    /// <summary>Gets the bytes of the message.</summary>
    internal int Length { get; }

    /// <summary>Gets a value indicating whether the message's numbers are big-endian.</summary>
    internal bool BigEndian { get; }

    /// <summary>Gets the kind of message.</summary>
    internal DBusMessageType Type { get; }

    /// <summary>Gets the header's flags.</summary>
    internal byte Flags { get; }

    /// <summary>Gets the serial the sender gave the message.</summary>
    internal uint Serial { get; private set; }

    /// <summary>Gets the serial of the call a reply answers, or zero.</summary>
    internal uint ReplySerial { get; private set; }

    /// <summary>Gets the object path; empty when the header has none, which D-Bus never allows as a path.</summary>
    internal string Path { get; private set; } = string.Empty;

    /// <summary>Gets the interface; empty when the header has none, which D-Bus never allows as a name.</summary>
    internal string Interface { get; private set; } = string.Empty;

    /// <summary>Gets the member; empty when the header has none, which D-Bus never allows as a name.</summary>
    internal string Member { get; private set; } = string.Empty;

    /// <summary>Gets the name of the error a failed call replies with, or <see langword="null"/>.</summary>
    internal string? ErrorName { get; private set; }

    /// <summary>Gets the destination, or <see langword="null"/>.</summary>
    internal string? Destination { get; private set; }

    /// <summary>Gets the sender's unique name, which the bus sets, or <see langword="null"/>.</summary>
    internal string? Sender { get; private set; }

    /// <summary>Gets the signature of the body; empty when the body is empty.</summary>
    internal string Signature { get; private set; } = string.Empty;

    /// <summary>Gets where the body begins.</summary>
    internal int BodyStart { get; private set; }

    /// <summary>Gets whether the sender asked for no reply.</summary>
    internal bool NoReplyExpected => (Flags & DBusProtocol.NoReplyExpected) != 0;

    /// <summary>Returns the buffer, once; only the message's one owner disposes it.</summary>
    public void Dispose()
    {
        if (_buffer.Length == 0)
        {
            return;
        }

        ArrayPool<byte>.Shared.Return(_buffer);
        _buffer = [];
    }

    /// <summary>Reads the header of a message received whole.</summary>
    /// <param name="buffer">The rented buffer that holds it; the message owns it, and returns it even when the header is bad.</param>
    /// <param name="length">The bytes of the message.</param>
    /// <returns>The message.</returns>
    internal static DBusMessage Read(byte[] buffer, int length)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var message = new DBusMessage(buffer, length);
        try
        {
            message.ReadHeader();
            return message;
        }
        catch
        {
            message.Dispose();
            throw;
        }
    }

    /// <summary>Gets a reader at the start of the body.</summary>
    /// <returns>The reader.</returns>
    internal DBusMessageReader GetBodyReader() => new(_buffer.AsSpan(0, Length), BodyStart, BigEndian);

    /// <summary>Reads the serial and the header fields, and finds where the body begins.</summary>
    /// <exception cref="InvalidDataException">The header is of an unknown version or runs past the end of the message.</exception>
    private void ReadHeader()
    {
        if (_buffer[DBusProtocol.VersionOffset] != DBusProtocol.Version)
        {
            throw new InvalidDataException("The message is of an unknown version of D-Bus.");
        }

        var reader = new DBusMessageReader(_buffer.AsSpan(0, Length), DBusProtocol.SerialOffset, BigEndian);
        Serial = reader.ReadUInt32();
        var end = reader.ReadArrayStart(DBusProtocol.StructAlignment);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var code = reader.ReadByte();
            var type = reader.ReadSignature();
            ReadField(ref reader, code, type);
        }

        reader.AlignStruct();
        BodyStart = reader.Position;
    }

    /// <summary>Reads one header field, passing over one this side does not use.</summary>
    /// <param name="reader">The reader, on the field's value.</param>
    /// <param name="code">The field's code.</param>
    /// <param name="type">The signature of its value.</param>
    private void ReadField(ref DBusMessageReader reader, byte code, string type)
    {
        switch (code)
        {
            case DBusProtocol.PathField:
            {
                Path = reader.ReadObjectPath();
                break;
            }

            case DBusProtocol.InterfaceField:
            {
                Interface = reader.ReadString();
                break;
            }

            case DBusProtocol.MemberField:
            {
                Member = reader.ReadString();
                break;
            }

            default:
            {
                ReadOtherField(ref reader, code, type);
                break;
            }
        }
    }

    /// <summary>Reads a header field other than the path, interface and member.</summary>
    /// <param name="reader">The reader, on the field's value.</param>
    /// <param name="code">The field's code.</param>
    /// <param name="type">The signature of its value.</param>
    private void ReadOtherField(ref DBusMessageReader reader, byte code, string type)
    {
        switch (code)
        {
            case DBusProtocol.ErrorNameField:
            {
                ErrorName = reader.ReadString();
                break;
            }

            case DBusProtocol.ReplySerialField:
            {
                ReplySerial = reader.ReadUInt32();
                break;
            }

            case DBusProtocol.DestinationField:
            {
                Destination = reader.ReadString();
                break;
            }

            case DBusProtocol.SenderField:
            {
                Sender = reader.ReadString();
                break;
            }

            case DBusProtocol.SignatureField:
            {
                Signature = reader.ReadSignature();
                break;
            }

            default:
            {
                reader.SkipValue(type);
                break;
            }
        }
    }
}
