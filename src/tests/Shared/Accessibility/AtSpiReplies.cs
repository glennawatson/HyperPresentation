// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Reads the replies the AT-SPI server sends, and writes the arguments of the requests the tests make.</summary>
internal static class AtSpiReplies
{
    /// <summary>Reads a string reply.</summary>
    internal static readonly Func<DBusMessage, string> ReadString = static message => message.GetBodyReader().ReadString();

    /// <summary>Reads a 32 bit reply.</summary>
    internal static readonly Func<DBusMessage, int> ReadInt = static message => message.GetBodyReader().ReadInt32();

    /// <summary>Reads an unsigned 32 bit reply.</summary>
    internal static readonly Func<DBusMessage, uint> ReadUInt = static message => message.GetBodyReader().ReadUInt32();

    /// <summary>Reads a boolean reply.</summary>
    internal static readonly Func<DBusMessage, bool> ReadBool = static message => message.GetBodyReader().ReadBool();

    /// <summary>Reads a signed 16 bit reply.</summary>
    internal static readonly Func<DBusMessage, short> ReadShort = static message => message.GetBodyReader().ReadInt16();

    /// <summary>Reads a double reply.</summary>
    internal static readonly Func<DBusMessage, double> ReadDouble = static message => message.GetBodyReader().ReadDouble();

    /// <summary>Reads a reply that is a variant holding a string.</summary>
    internal static readonly Func<DBusMessage, string> ReadVariantString = static message =>
    {
        var reader = message.GetBodyReader();
        return reader.ReadSignature() == "s" ? reader.ReadString() : throw new InvalidDataException("The variant does not hold a string.");
    };

    /// <summary>Reads a reply that is a variant holding a 32 bit number.</summary>
    internal static readonly Func<DBusMessage, int> ReadVariantInt = static message =>
    {
        var reader = message.GetBodyReader();
        return reader.ReadSignature() == "i" ? reader.ReadInt32() : throw new InvalidDataException("The variant does not hold a 32 bit number.");
    };

    /// <summary>Reads a string to string map reply.</summary>
    internal static readonly Func<DBusMessage, Dictionary<string, string>> ReadMap = static message =>
    {
        var reader = message.GetBodyReader();
        return ReadEntries(ref reader);
    };

    /// <summary>Reads the object path of a reference reply.</summary>
    internal static readonly Func<DBusMessage, string> ReadReferencePath = static message =>
    {
        var reader = message.GetBodyReader();
        reader.AlignStruct();
        _ = reader.ReadString();
        return reader.ReadObjectPath();
    };

    /// <summary>Reads the object paths of a list of references.</summary>
    internal static readonly Func<DBusMessage, string[]> ReadReferencePaths = static message =>
    {
        var reader = message.GetBodyReader();
        var paths = new List<string>();
        var end = reader.ReadArrayStart(DBusProtocol.StructAlignment);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            _ = reader.ReadString();
            paths.Add(reader.ReadObjectPath());
        }

        return [.. paths];
    };

    /// <summary>Reads the numbers of an unsigned 32 bit list reply.</summary>
    internal static readonly Func<DBusMessage, uint[]> ReadUIntList = static message =>
    {
        var reader = message.GetBodyReader();
        var values = new List<uint>();
        var end = reader.ReadArrayStart(DBusProtocol.IntAlignment);
        while (reader.HasNext(end))
        {
            values.Add(reader.ReadUInt32());
        }

        return [.. values];
    };

    /// <summary>Reads the strings of a string list reply.</summary>
    internal static readonly Func<DBusMessage, string[]> ReadStringList = static message =>
    {
        var reader = message.GetBodyReader();
        var values = new List<string>();
        var end = reader.ReadArrayStart(DBusProtocol.IntAlignment);
        while (reader.HasNext(end))
        {
            values.Add(reader.ReadString());
        }

        return [.. values];
    };

    /// <summary>Reads how many relations a relation set reply holds.</summary>
    internal static readonly Func<DBusMessage, int> ReadRelationCount = static message =>
    {
        var reader = message.GetBodyReader();
        var count = 0;
        var end = reader.ReadArrayStart(DBusProtocol.StructAlignment);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            _ = reader.ReadUInt32();
            reader.SkipValue("a(so)");
            count++;
        }

        return count;
    };

    /// <summary>Reads the names of the keys of a property map reply.</summary>
    internal static readonly Func<DBusMessage, string[]> ReadPropertyNames = static message =>
    {
        var reader = message.GetBodyReader();
        var names = new List<string>();
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            names.Add(reader.ReadString());
            reader.SkipValue(reader.ReadSignature());
        }

        return [.. names];
    };

    /// <summary>Reads the names of the actions of a list reply.</summary>
    internal static readonly Func<DBusMessage, string[]> ReadActionNames = static message =>
    {
        var reader = message.GetBodyReader();
        var names = new List<string>();
        var end = reader.ReadArrayStart(DBusProtocol.StructAlignment);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            names.Add(reader.ReadString());
            _ = reader.ReadString();
            _ = reader.ReadString();
        }

        return [.. names];
    };

    /// <summary>Reads a stretch of text with where it starts and ends.</summary>
    internal static readonly Func<DBusMessage, Stretch> ReadStretch = static message =>
    {
        var reader = message.GetBodyReader();
        var text = reader.ReadString();
        var start = reader.ReadInt32();
        return new(text, start, reader.ReadInt32());
    };

    /// <summary>Reads a box.</summary>
    internal static readonly Func<DBusMessage, Box> ReadBox = static message =>
    {
        var reader = message.GetBodyReader();
        reader.AlignStruct();
        return new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    };

    /// <summary>Reads two numbers, as the first two parts of a box.</summary>
    internal static readonly Func<DBusMessage, Box> ReadTwoInts = static message =>
    {
        var reader = message.GetBodyReader();
        return new(reader.ReadInt32(), reader.ReadInt32(), 0, 0);
    };

    /// <summary>Reads the run of formatting that covers an offset.</summary>
    internal static readonly Func<DBusMessage, AttributeRun> ReadAttributeRun = static message =>
    {
        var reader = message.GetBodyReader();
        var map = ReadEntries(ref reader);
        var start = reader.ReadInt32();
        return new(map.Count, start, reader.ReadInt32());
    };

    /// <summary>Writes two numbers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    internal static void WriteTwoInts(ref DBusMessageWriter writer, int first, int second)
    {
        writer.WriteInt32(first);
        writer.WriteInt32(second);
    }

    /// <summary>Writes a point and a coordinate type.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    internal static void WritePoint(ref DBusMessageWriter writer, int x, int y, uint coordinateType)
    {
        writer.WriteInt32(x);
        writer.WriteInt32(y);
        writer.WriteUInt32(coordinateType);
    }

    /// <summary>Writes an offset and a second number.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="other">The second number.</param>
    internal static void WriteOffsetAndUInt(ref DBusMessageWriter writer, int offset, uint other)
    {
        writer.WriteInt32(offset);
        writer.WriteUInt32(other);
    }

    /// <summary>Reads the entries of a string to string map.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The map.</returns>
    private static Dictionary<string, string> ReadEntries(ref DBusMessageReader reader)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var key = reader.ReadString();
            map[key] = reader.ReadString();
        }

        return map;
    }

    /// <summary>A box, or up to four numbers.</summary>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    internal sealed record Box(int X, int Y, int Width, int Height);

    /// <summary>A stretch of text.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Start">Where it starts.</param>
    /// <param name="End">Where it ends.</param>
    internal sealed record Stretch(string Text, int Start, int End);

    /// <summary>The formatting that covers a stretch of text.</summary>
    /// <param name="Count">How many attributes.</param>
    /// <param name="Start">Where the run starts.</param>
    /// <param name="End">Where it ends.</param>
    internal sealed record AttributeRun(int Count, int Start, int End);
}
