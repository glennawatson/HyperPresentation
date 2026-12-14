// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Fuzzes the code that reads what the window system sends: Wayland messages from the compositor, the XKB key map it hands over, and
/// Win32 window messages. Any bytes or numbers are read without anything but a documented refusal escaping, and what is read matches a
/// plain reading of the same bytes.
/// </summary>
public sealed class NativeInputFuzzTests
{
    /// <summary>The bytes of a Wayland message head.</summary>
    private const int HeadBytes = 8;

    /// <summary>The bytes of a Wayland word.</summary>
    private const int Word = 4;

    /// <summary>The most bytes of a generated message body.</summary>
    private const int MostBody = 48;

    /// <summary>The most arguments read from one message.</summary>
    private const int MostReads = 8;

    /// <summary>The key codes an XKB map holds.</summary>
    private const uint KeyCodes = 256;

    /// <summary>The most declarations in one section of a generated keymap.</summary>
    private const int MostFragments = 6;

    /// <summary>The largest length word that fits a generated body, so most lengths are usable.</summary>
    private const int FittingLength = MostBody / 2;

    /// <summary>The divisor of a Wayland fixed point number.</summary>
    private const double FixedScale = 256;

    /// <summary>The mark of an argument refused for running past the end of the message.</summary>
    private const string Refused = "refused";

    /// <summary>The mark of a skipped array.</summary>
    private const string SkippedArray = "array";

    /// <summary>The mark of a null string.</summary>
    private const string NullText = "null";

    /// <summary>Key code declarations, some well formed and some not.</summary>
    private static readonly string[] KeyFragments =
    [
        "<AD01> = 24;",
        "<AD06> = 29;",
        "<KP1> = 87;",
        "<FAR> = 9999;",
        "<NEG> = x;",
        "<NONE> 3;",
        "alias <AC12> = <AD01>;",
        "alias <AC13> = <MISSING>;",
        "alias <AC14> <AD01>;",
        "alias",
        "minimum = 8;",
        ";",
        "}",
    ];

    /// <summary>Symbol declarations, some well formed and some not.</summary>
    private static readonly string[] SymbolFragments =
    [
        "key <AD01> { [ q, Q, at, Greek_OMEGA ] };",
        "key <AC12> { [ { a, b }, 0x1000041, 0xzz, NoSuchSymbolAtAll ] };",
        "key <AD06> { type= \"ALPHABETIC\", symbols[Group1]= [ z, Z ], symbols[Group2]= [ Cyrillic_en, Cyrillic_EN ] };",
        "key <KP1> { actions[Group1]= [ NoAction() ], [ KP_End, KP_1 ] };",
        "key <KP1> { type[Group1]= \"TWO_LEVEL\", symbols[Group9]= [ a ], symbols= [ b ] };",
        "key <AD01> { symbols[] = [ 1, 2, 3, 4, 5, 6, 7, 8, 9 ] };",
        "key <FAR> { [ q ] };",
        "key <MISSING> { [ q ], [ w ], [ e ], [ r ], [ t ] };",
        "key <AD01> [ q ];",
        "key <AD01> { [ VeryLongKeySymbolNameThatNoKeyboardEverHasButAMapCouldStillSayIt_AndThenSomeMoreOfIt ] };",
        "name[group1]=\"German\";",
        "key",
        "symbols[",
        ";",
        "}",
    ];

    /// <summary>What reading one argument does.</summary>
    private enum ArgumentRead
    {
        /// <summary>Reads an unsigned number.</summary>
        UInt = 0,

        /// <summary>Reads a string.</summary>
        Text = 1,

        /// <summary>Reads a fixed point number.</summary>
        Fixed = 2,

        /// <summary>Skips an array.</summary>
        Array = 3,
    }

    /// <summary>Gets a message body built from words: small lengths that fit, and any numbers.</summary>
    private static Gen<byte[]> Bodies { get; } = Gen.Frequency(
            (FuzzCounts.Common, Gen.Int[0, FittingLength].Select(static value => (uint)value)),
            (FuzzCounts.Rare, Gen.UInt))
        .Array[0, MostBody / Word]
        .Select(static words =>
        {
            var bytes = new byte[words.Length * Word];
            for (var index = 0; index < words.Length; index++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * Word), words[index]);
            }

            return bytes;
        });

    /// <summary>Verifies that a message head is read only when the whole message is there, and reads the fields a plain reading gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WaylandHead_AnyBytes_IsReadOnlyWhenTheMessageIsWhole()
    {
        var checkedCases = 0;
        var heads = Gen.Select(Gen.UInt, Gen.Int[0, ushort.MaxValue], Gen.Int[0, MostBody + HeadBytes], Gen.Int[0, MostBody + HeadBytes], static (id, opcode, size, length) =>
        {
            var stream = new byte[length];
            if (length >= HeadBytes)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(stream, id);
                BinaryPrimitives.WriteUInt32LittleEndian(stream.AsSpan(Word), ((uint)size << 16) | (uint)opcode);
            }

            return stream;
        });
        Gen.Frequency((FuzzCounts.Common, heads), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBody])).Sample(
            stream =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var read = WaylandMessageReader.TryReadHeader(stream, out var header);
                if (stream.Length < HeadBytes)
                {
                    return !read;
                }

                var second = BinaryPrimitives.ReadUInt32LittleEndian(stream.AsSpan(Word));
                var size = (int)(second >> 16);
                var whole = size >= HeadBytes && size <= stream.Length;
                return read == whole && (!whole || header == new WaylandHeader(BinaryPrimitives.ReadUInt32LittleEndian(stream), (int)(second & 0xFFFF), size));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that reading any arguments from any message body gives what a plain reading gives, and that an argument running past
    /// the end of the message is refused, never read from beyond it or from before where the reader had got to.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WaylandArguments_AnyBody_MatchAPlainReading()
    {
        var checkedCases = 0;
        Gen.Select(Bodies, Gen.Enum<ArgumentRead>().Array[0, MostReads]).Sample(
            (body, reads) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Read(body, reads) == Plain(body, reads);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that any key map text, whole, cut short, with bytes changed or made up, is read into a map or refused as naming no keys,
    /// and that a key looked up in any group and level of a map read gives a symbol without failing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task XkbKeymap_AnyText_IsReadOrRefused()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Key symbol names are looked up in libX11, which is on Linux.");
        }

        var sample = Encoding.UTF8.GetBytes(WaylandSampleKeymap.Text);
        var damaged = Gen.Select(Gen.Int[0, sample.Length], Gen.Int[0, sample.Length - 1].Array[0, MostReads], Gen.Byte.Array[MostReads], (cut, places, bytes) =>
        {
            var text = sample[..cut];
            for (var index = 0; index < places.Length; index++)
            {
                if (places[index] < text.Length)
                {
                    text[places[index]] = bytes[index];
                }
            }

            return text;
        });
        var checkedCases = 0;
        Gen.Select(Gen.Frequency((FuzzCounts.Common, damaged), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBody])), Gen.UInt, Gen.Int, Gen.Int).Sample(
            (text, keycode, group, level) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                if (XkbKeymap.Parse(text) is not { } map)
                {
                    return true;
                }

                // A key past the map's last has no symbol, and any key inside it is looked up without failing.
                _ = map.Symbol(keycode % KeyCodes, group, level);
                return map.GroupCount > 0 && (keycode < KeyCodes || map.Symbol(keycode, group, level) == 0);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any arrangement of keymap declarations, well formed or not, is read and looked up without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task XkbKeymap_AnyDeclarations_AreReadOrRefused()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Key symbol names are looked up in libX11, which is on Linux.");
        }

        var checkedCases = 0;
        Gen.Select(Gen.OneOf(KeyFragments).Array[0, MostFragments], Gen.OneOf(SymbolFragments).Array[0, MostFragments], Gen.Int[0, KeyFragments.Length]).Sample(
            (codes, symbols, cut) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = $"xkb_keymap {{ xkb_keycodes {(cut == 0 ? string.Empty : "{")} {string.Join(' ', codes)} }}; "
                    + $"xkb_symbols {(cut == 1 ? string.Empty : "{")} {string.Join(' ', symbols)} }}; }};";
                if (XkbKeymap.Parse(Encoding.UTF8.GetBytes(text)) is not { } map)
                {
                    return true;
                }

                for (uint code = 0; code < KeyCodes; code++)
                {
                    _ = map.Symbol(code, codes.Length % (1 + 1 + 1), symbols.Length % (1 + 1 + 1 + 1 + 1));
                }

                return map.Symbol(KeyCodes, 0, 0) == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Reads arguments with the real reader.</summary>
    /// <param name="body">The message body.</param>
    /// <param name="reads">The arguments to read.</param>
    /// <returns>What was read, ending with a refusal mark if one was refused.</returns>
    private static string Read(byte[] body, ArgumentRead[] reads)
    {
        var reader = new WaylandMessageReader(new WaylandHeader(1, 0, body.Length + HeadBytes), body);
        var seen = new List<string>();
        foreach (var read in reads)
        {
            try
            {
                seen.Add(read switch
                {
                    ArgumentRead.UInt => reader.ReadUInt().ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ArgumentRead.Text => reader.ReadString() ?? NullText,
                    ArgumentRead.Fixed => reader.ReadFixed().ToString(System.Globalization.CultureInfo.InvariantCulture),
                    _ => Skipped(ref reader),
                });
            }
            catch (ArgumentOutOfRangeException)
            {
                seen.Add(Refused);
                break;
            }
        }

        return string.Join('|', seen);
    }

    /// <summary>Skips an array with the real reader.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The mark of a skipped array.</returns>
    private static string Skipped(ref WaylandMessageReader reader)
    {
        reader.SkipArray();
        return SkippedArray;
    }

    /// <summary>Reads arguments the plain way, with every bound checked in whole numbers.</summary>
    /// <param name="body">The message body.</param>
    /// <param name="reads">The arguments to read.</param>
    /// <returns>What was read, ending with a refusal mark if one ran past the end.</returns>
    private static string Plain(byte[] body, ArgumentRead[] reads)
    {
        var seen = new List<string>();
        long position = 0;
        foreach (var read in reads)
        {
            var argument = PlainArgument(body, read, ref position);
            seen.Add(argument ?? Refused);
            if (argument is null)
            {
                break;
            }
        }

        return string.Join('|', seen);
    }

    /// <summary>Reads one argument the plain way.</summary>
    /// <param name="body">The message body.</param>
    /// <param name="read">The argument to read.</param>
    /// <param name="position">Where the argument starts, moved past it.</param>
    /// <returns>What was read, or <see langword="null"/> when it runs past the end of the body.</returns>
    private static string? PlainArgument(byte[] body, ArgumentRead read, ref long position)
    {
        if (position + Word > body.Length)
        {
            return null;
        }

        var word = BinaryPrimitives.ReadUInt32LittleEndian(body.AsSpan((int)position));
        position += Word;
        switch (read)
        {
            case ArgumentRead.UInt:
            {
                return word.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            case ArgumentRead.Fixed:
            {
                return ((int)word / FixedScale).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            case ArgumentRead.Text when (int)word == 0:
            {
                return NullText;
            }

            default:
            {
                // A string's length counts its terminator, which is not read; an array's is all its bytes.
                long length = (int)word;
                var taken = read == ArgumentRead.Text ? length - 1 : length;
                var padded = (length + (Word - 1)) & ~(long)(Word - 1);
                if (length < 0 || position + taken > body.Length || (read == ArgumentRead.Array && position + padded > body.Length))
                {
                    return null;
                }

                var text = read == ArgumentRead.Text ? Encoding.UTF8.GetString(body, (int)position, (int)taken) : SkippedArray;
                position += padded;
                return text;
            }
        }
    }
}
