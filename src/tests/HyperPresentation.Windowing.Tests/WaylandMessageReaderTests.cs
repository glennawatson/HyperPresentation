// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how Wayland messages are cut out of a byte stream and read, and how a message is written when it outgrows the buffer.</summary>
public sealed class WaylandMessageReaderTests
{
    /// <summary>The object id of the test messages.</summary>
    private const uint ObjectId = 7;

    /// <summary>The opcode of the test messages.</summary>
    private const int Opcode = 3;

    /// <summary>The bytes in a word.</summary>
    private const int Word = 4;

    /// <summary>The bits the size is shifted by in a message head.</summary>
    private const int SizeShift = 16;

    /// <summary>One and a half.</summary>
    private const double OneAndAHalf = 1.5;

    /// <summary>A fixed point number holding one and a half.</summary>
    private const int OneAndAHalfFixed = 384;

    /// <summary>The bytes in a string that is longer than the writer's first buffer.</summary>
    private const int LongTextLength = 5000;

    /// <summary>Verifies a head is only read when the whole message is there, and that a size that cannot hold the head is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadHeader_NeedsTheWholeMessage()
    {
        var whole = Message([]);

        await Assert.That(WaylandMessageReader.TryReadHeader(whole.AsSpan(0, WaylandHeader.Length - 1), out _)).IsFalse();
        await Assert.That(WaylandMessageReader.TryReadHeader(Message([0, 0]).AsSpan(0, WaylandHeader.Length + Word), out _)).IsFalse();
        await Assert.That(WaylandMessageReader.TryReadHeader(Message([0, 0]).AsSpan(0, WaylandHeader.Length + Word), out _)).IsFalse();
        await Assert.That(WaylandMessageReader.TryReadHeader(new byte[WaylandHeader.Length], out _)).IsFalse();
        await Assert.That(WaylandMessageReader.TryReadHeader(whole, out var header)).IsTrue();
        await Assert.That(header.ObjectId).IsEqualTo(ObjectId);
        await Assert.That(header.Opcode).IsEqualTo(Opcode);
        await Assert.That(header.Size).IsEqualTo(WaylandHeader.Length);
    }

    /// <summary>Verifies a null string, a padded string, a fixed point number and a skipped array are read in turn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arguments_AreReadInOrder()
    {
        var bytes = Message([0, Pad("abc"), OneAndAHalfFixed, Word, 0xDEADBEEF, Word]);
        _ = WaylandMessageReader.TryReadHeader(bytes, out var header);
        var reader = new WaylandMessageReader(header, bytes.AsSpan(WaylandHeader.Length));

        var none = reader.ReadString();
        var text = reader.ReadString();
        var fixedPoint = reader.ReadFixed();
        reader.SkipArray();
        var last = reader.ReadInt();

        await Assert.That(none).IsNull();
        await Assert.That(text).IsEqualTo("abc");
        await Assert.That(fixedPoint).IsEqualTo(OneAndAHalf);
        await Assert.That(last).IsEqualTo(Word);
    }

    /// <summary>Verifies a request longer than the writer's first buffer is written whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Writer_GrowsForALongString()
    {
        var writer = new WaylandMessageWriter();
        var text = new string('a', LongTextLength);

        writer.Begin(ObjectId, Opcode);
        writer.WriteString(text);
        writer.End();

        _ = WaylandMessageReader.TryReadHeader(writer.Written, out var header);
        var reader = new WaylandMessageReader(header, writer.Written[WaylandHeader.Length..]);
        await Assert.That(reader.ReadString()).IsEqualTo(text);
    }

    /// <summary>
    /// Verifies that an array whose length is the largest word is refused as running past the message, where padding the length used
    /// to wrap it round to nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SkipArray_LongestLength_IsRefused()
    {
        var message = Message([uint.MaxValue]);
        _ = WaylandMessageReader.TryReadHeader(message, out var header);

        await Assert.That(() =>
        {
            var reader = new WaylandMessageReader(header, message.AsSpan(WaylandHeader.Length));
            reader.SkipArray();
        }).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Makes the bytes of a message from its words and padded strings.</summary>
    /// <param name="parts">The words, as <see cref="uint"/>, and padded strings, as <see cref="byte"/> arrays.</param>
    /// <returns>The message bytes.</returns>
    private static byte[] Message(object[] parts)
    {
        var body = new List<byte>();
        foreach (var part in parts)
        {
            if (part is byte[] raw)
            {
                body.AddRange(raw);
                continue;
            }

            var word = new byte[Word];
            BinaryPrimitives.WriteUInt32LittleEndian(word, Convert.ToUInt32(part));
            body.AddRange(word);
        }

        var message = new byte[WaylandHeader.Length + body.Count];
        BinaryPrimitives.WriteUInt32LittleEndian(message, ObjectId);
        BinaryPrimitives.WriteUInt32LittleEndian(message.AsSpan(Word), (uint)((message.Length << SizeShift) | Opcode));
        body.CopyTo(message, WaylandHeader.Length);
        return message;
    }

    /// <summary>Makes the words of a string argument: its length with the terminator, then the text and padding.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Pad(string text)
    {
        var length = text.Length + 1;
        var bytes = new byte[Word + ((length + Word - 1) & ~(Word - 1))];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, (uint)length);
        _ = System.Text.Encoding.UTF8.GetBytes(text, bytes.AsSpan(Word));
        return bytes;
    }
}
