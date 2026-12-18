// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Reads one Wayland event from a span of bytes.</summary>
[System.Diagnostics.DebuggerDisplay("WaylandMessageReader: at {_position}")]
public ref struct WaylandMessageReader
{
    /// <summary>The Wayland word size in bytes.</summary>
    private const int Word = 4;

    /// <summary>The mask of the opcode in the second head word.</summary>
    private const uint OpcodeMask = 0xFFFF;

    /// <summary>The shift of the size in the second head word.</summary>
    private const int SizeShift = 16;

    /// <summary>The divisor of a Wayland fixed point number.</summary>
    private const double FixedScale = 256.0;

    /// <summary>The bytes of the message after its head.</summary>
    private readonly ReadOnlySpan<byte> _body;

    /// <summary>How far the arguments have been read.</summary>
    private int _position;

    /// <summary>Initializes a new instance of the <see cref="WaylandMessageReader"/> struct.</summary>
    /// <param name="header">The message head.</param>
    /// <param name="body">The bytes after the head.</param>
    public WaylandMessageReader(in WaylandHeader header, ReadOnlySpan<byte> body)
    {
        Header = header;
        _body = body;
        _position = 0;
    }

    /// <summary>Gets the message head.</summary>
    public readonly WaylandHeader Header { get; }

    /// <summary>Gets a value indicating whether an argument was asked for that the message is too short to hold.</summary>
    internal bool IsShort { get; private set; }

    /// <summary>Tries to read a message head from the front of the stream.</summary>
    /// <param name="stream">The received bytes.</param>
    /// <param name="header">Receives the head.</param>
    /// <returns><see langword="true"/> when the whole message is present.</returns>
    public static bool TryReadHeader(ReadOnlySpan<byte> stream, out WaylandHeader header)
    {
        header = default;
        if (stream.Length < WaylandHeader.Length)
        {
            return false;
        }

        var second = BinaryPrimitives.ReadUInt32LittleEndian(stream[Word..]);
        var size = (int)(second >> SizeShift);
        if (size < WaylandHeader.Length || stream.Length < size)
        {
            return false;
        }

        header = new(BinaryPrimitives.ReadUInt32LittleEndian(stream), (int)(second & OpcodeMask), size);
        return true;
    }

    /// <summary>Reads an unsigned argument.</summary>
    /// <returns>The value.</returns>
    public uint ReadUInt()
    {
        Require(Word);
        var value = BinaryPrimitives.ReadUInt32LittleEndian(_body[_position..]);
        _position += Word;
        return value;
    }

    /// <summary>Reads a signed argument.</summary>
    /// <returns>The value.</returns>
    public int ReadInt() => (int)ReadUInt();

    /// <summary>Reads a string argument.</summary>
    /// <returns>The string without its terminator, or <see langword="null"/> for a null string.</returns>
    public string? ReadString()
    {
        var length = (int)ReadUInt();
        if (length == 0)
        {
            return null;
        }

        Require(length - 1);
        var text = Encoding.UTF8.GetString(_body.Slice(_position, length - 1));
        _position += (length + (Word - 1)) & ~(Word - 1);
        return text;
    }

    /// <summary>Reads a fixed point argument, which holds 24 whole bits and 8 fraction bits.</summary>
    /// <returns>The value.</returns>
    public double ReadFixed() => ReadInt() / FixedScale;

    /// <summary>Skips an array argument, which the head does not use.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The array, with its padding, runs past the end of the message.</exception>
    public void SkipArray()
    {
        // A length past the rest of the message is refused, as reading past it is, before padding it can wrap the length round.
        var length = ReadUInt();
        Require((int)Math.Min(length, int.MaxValue));
        var padded = ((int)length + (Word - 1)) & ~(Word - 1);
        Require(padded);
        _position += padded;
    }

    /// <summary>Refuses to read past the end of the message, and marks the message as too short.</summary>
    /// <param name="bytes">The bytes about to be read.</param>
    /// <exception cref="ArgumentOutOfRangeException">The message does not hold them.</exception>
    private void Require(int bytes)
    {
        if ((uint)bytes <= (uint)(_body.Length - _position))
        {
            return;
        }

        IsShort = true;
        throw new ArgumentOutOfRangeException(nameof(bytes), bytes, "The message is too short to hold this argument.");
    }
}
