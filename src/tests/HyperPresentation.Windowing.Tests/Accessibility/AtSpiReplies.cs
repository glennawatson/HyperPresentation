// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Reads the replies the AT-SPI server sends, and writes the arguments of the requests the tests make.</summary>
internal static class AtSpiReplies
{
    /// <summary>Reads a string reply.</summary>
    internal static readonly MessageValueReader<string> ReadString = static (message, _) => message.GetBodyReader().ReadString();

    /// <summary>Reads a 32 bit reply.</summary>
    internal static readonly MessageValueReader<int> ReadInt = static (message, _) => message.GetBodyReader().ReadInt32();

    /// <summary>Reads an unsigned 32 bit reply.</summary>
    internal static readonly MessageValueReader<uint> ReadUInt = static (message, _) => message.GetBodyReader().ReadUInt32();

    /// <summary>Reads a boolean reply.</summary>
    internal static readonly MessageValueReader<bool> ReadBool = static (message, _) => message.GetBodyReader().ReadBool();

    /// <summary>Reads a signed 16 bit reply.</summary>
    internal static readonly MessageValueReader<short> ReadShort = static (message, _) => message.GetBodyReader().ReadInt16();

    /// <summary>Reads a double reply.</summary>
    internal static readonly MessageValueReader<double> ReadDouble = static (message, _) => message.GetBodyReader().ReadDouble();

    /// <summary>Reads a string to string map reply.</summary>
    internal static readonly MessageValueReader<Dictionary<string, string>> ReadMap = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        return ReadEntries(ref reader);
    };

    /// <summary>Reads the object path of a reference reply.</summary>
    internal static readonly MessageValueReader<string> ReadReferencePath = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        reader.AlignStruct();
        _ = reader.ReadString();
        return reader.ReadObjectPathAsString();
    };

    /// <summary>Reads the object paths of a list of references.</summary>
    internal static readonly MessageValueReader<string[]> ReadReferencePaths = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var paths = new List<string>();
        var end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            _ = reader.ReadString();
            paths.Add(reader.ReadObjectPathAsString());
        }

        return [.. paths];
    };

    /// <summary>Reads the numbers of an unsigned 32 bit list reply.</summary>
    internal static readonly MessageValueReader<uint[]> ReadUIntList = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var values = new List<uint>();
        var end = reader.ReadArrayStart(DBusType.UInt32);
        while (reader.HasNext(end))
        {
            values.Add(reader.ReadUInt32());
        }

        return [.. values];
    };

    /// <summary>Reads the strings of a string list reply.</summary>
    internal static readonly MessageValueReader<string[]> ReadStringList = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var values = new List<string>();
        var end = reader.ReadArrayStart(DBusType.String);
        while (reader.HasNext(end))
        {
            values.Add(reader.ReadString());
        }

        return [.. values];
    };

    /// <summary>Reads how many relations a relation set reply holds.</summary>
    internal static readonly MessageValueReader<int> ReadRelationCount = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var count = 0;
        var end = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            _ = reader.ReadUInt32();
            count++;
            reader.SkipTo(end);
        }

        return count;
    };

    /// <summary>Reads the names of the keys of a property map reply.</summary>
    internal static readonly MessageValueReader<string[]> ReadPropertyNames = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var names = new List<string>();
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            names.Add(reader.ReadString());
            _ = reader.ReadVariantValue();
        }

        return [.. names];
    };

    /// <summary>Reads the names of the actions of a list reply.</summary>
    internal static readonly MessageValueReader<string[]> ReadActionNames = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var names = new List<string>();
        var end = reader.ReadArrayStart(DBusType.Struct);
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
    internal static readonly MessageValueReader<Stretch> ReadStretch = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        var text = reader.ReadString();
        var start = reader.ReadInt32();
        return new(text, start, reader.ReadInt32());
    };

    /// <summary>Reads a box.</summary>
    internal static readonly MessageValueReader<Box> ReadBox = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        reader.AlignStruct();
        return new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
    };

    /// <summary>Reads two numbers, as the first two parts of a box.</summary>
    internal static readonly MessageValueReader<Box> ReadTwoInts = static (message, _) =>
    {
        var reader = message.GetBodyReader();
        return new(reader.ReadInt32(), reader.ReadInt32(), 0, 0);
    };

    /// <summary>Reads the run of formatting that covers an offset.</summary>
    internal static readonly MessageValueReader<AttributeRun> ReadAttributeRun = static (message, _) =>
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
    internal static void WriteTwoInts(ref MessageWriter writer, int first, int second)
    {
        writer.WriteInt32(first);
        writer.WriteInt32(second);
    }

    /// <summary>Writes a point and a coordinate type.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="x">The horizontal place.</param>
    /// <param name="y">The vertical place.</param>
    /// <param name="coordinateType">The coordinate type.</param>
    internal static void WritePoint(ref MessageWriter writer, int x, int y, uint coordinateType)
    {
        writer.WriteInt32(x);
        writer.WriteInt32(y);
        writer.WriteUInt32(coordinateType);
    }

    /// <summary>Writes an offset and a second number.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="other">The second number.</param>
    internal static void WriteOffsetAndUInt(ref MessageWriter writer, int offset, uint other)
    {
        writer.WriteInt32(offset);
        writer.WriteUInt32(other);
    }

    /// <summary>Reads the entries of a string to string map.</summary>
    /// <param name="reader">The reader, positioned at the map.</param>
    /// <returns>The map.</returns>
    private static Dictionary<string, string> ReadEntries(ref Reader reader)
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
    /// <param name="X">The first number.</param>
    /// <param name="Y">The second number.</param>
    /// <param name="Width">The third number.</param>
    /// <param name="Height">The fourth number.</param>
    internal sealed record Box(int X, int Y, int Width, int Height);

    /// <summary>A stretch of text.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Start">Where it starts.</param>
    /// <param name="End">Where it ends.</param>
    internal sealed record Stretch(string Text, int Start, int End);

    /// <summary>The formatting that covers a stretch of text.</summary>
    /// <param name="Count">How many attributes there are.</param>
    /// <param name="Start">Where the run starts.</param>
    /// <param name="End">Where the run ends.</param>
    internal sealed record AttributeRun(int Count, int Start, int End);
}
