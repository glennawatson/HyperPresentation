// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Builds CFF fonts whose charstrings run any operators with any operands, in any layout of dictionaries, subroutines and font
/// selection, and damages them. Reading a glyph may fail only as a bad font.
/// </summary>
public sealed class CffFuzzTests
{
    /// <summary>The most commands in one charstring.</summary>
    private const int MostCommands = 14;

    /// <summary>The most charstrings or subroutines.</summary>
    private const int MostPrograms = 3;

    /// <summary>The most operands before one operator.</summary>
    private const int MostOperands = 14;

    /// <summary>The most operands when an operator takes many.</summary>
    private const int ManyOperands = 50;

    /// <summary>The bias of a small subroutine index.</summary>
    private const int SubrBias = 107;

    /// <summary>The largest number an operand often has.</summary>
    private const int Near = 40;

    /// <summary>The largest number an operand has.</summary>
    private const int Far = 32_000;

    /// <summary>The most bytes of data a subroutine offset is checked against.</summary>
    private const int MostData = 64;

    /// <summary>The largest value a one-byte dictionary number holds, either way.</summary>
    private const int SmallIntReach = 107;

    /// <summary>The byte of the one-byte dictionary number zero.</summary>
    private const int SmallIntBias = 139;

    /// <summary>The operator that says where the character strings are.</summary>
    private const byte CharStringsOperator = 17;

    /// <summary>The most operands in an entry and the most room for them.</summary>
    private const int MostEntries = 8;

    /// <summary>The operators charstrings are made of.</summary>
    private static readonly string[] Operators =
    [
        "hstem", "vstem", "vmoveto", "rlineto", "hlineto", "vlineto", "rrcurveto", "callsubr", "return", "endchar", "hstemhm", "hintmask",
        "cntrmask", "rmoveto", "hmoveto", "vstemhm", "rcurveline", "rlinecurve", "vvcurveto", "hhcurveto", "callgsubr", "vhcurveto",
        "hvcurveto", "reserved", "dotsection", "and", "or", "not", "abs", "add", "sub", "div", "neg", "eq", "drop", "put", "get",
        "ifelse", "random", "mul", "sqrt", "dup", "exch", "index", "roll", "hflex", "flex", "hflex1", "flex1", "escape-unknown",
    ];

    /// <summary>The operators a font's dictionaries write with numbers before them.</summary>
    private static readonly string[] Extras = ["bbox", "charset", "encoding", "matrix", "unknown", "defaultwidth", "nominalwidth", "subrs", "private", "charstrings", "fdarray", "fdselect", "ros"];

    /// <summary>Gets one operand, mostly small so it names subroutines, slots and counts.</summary>
    private static Gen<string> Operand { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-Near, Near].Select(Invariant)),
        (FuzzCounts.Common, Gen.Int[-SubrBias, -SubrBias + MostPrograms].Select(Invariant)),
        (FuzzCounts.Rare, Gen.Int[-Far, Far].Select(Invariant)),
        (FuzzCounts.Rare, Gen.Int[-Far, Far].Select(static value => $"{Invariant(value / Near)}.5")),
        (FuzzCounts.Rare, Gen.Byte.Array[0, MostPrograms].Select(static bytes => $"raw:{Convert.ToHexString(bytes)}")));

    /// <summary>Gets one operator with its operands.</summary>
    private static Gen<string> Command { get; } = Gen.Select(
        Operand.Array[Gen.Frequency((FuzzCounts.Common, Gen.Int[0, MostOperands]), (FuzzCounts.Rare, Gen.Int[0, ManyOperands]))],
        Gen.OneOf(Operators),
        static (operands, op) => $"{string.Join(' ', operands)} {op}");

    /// <summary>Gets a charstring.</summary>
    private static Gen<string> Program { get; } = Command.Array[0, MostCommands].Select(static commands => string.Join(' ', commands));

    /// <summary>Gets a choice of which font's dictionary each glyph uses.</summary>
    private static Gen<byte[]> Selection { get; } = Gen.OneOf(
        Gen.Const(Array.Empty<byte>()),
        Gen.Byte[0, 1].Array[0, MostPrograms + 1].Select(static fonts => (byte[])[0, .. fonts]),
        Gen.Select(Gen.Byte[0, MostPrograms], Gen.Byte[0, MostPrograms], Gen.Byte[0, MostPrograms]).Select(static (first, font, last) =>
            (byte[])[MostPrograms, 0, 1, 0, first, (byte)(font & 1), 0, last]),
        Gen.Byte.Array[0, MostCommands]);

    /// <summary>Gets a dictionary's extra entries.</summary>
    private static Gen<byte[]> Entries { get; } = Gen.Select(
        Gen.OneOf(Operand.Where(static operand => !operand.StartsWith("raw:", StringComparison.Ordinal)), Gen.OneOf("0.001", "1e-3", "-2.25", "1e5", ".5", "1e-7")).Array[0, MostPrograms + 1 + 1 + 1],
        Gen.OneOf(Extras),
        static (operands, op) => CffFontBuilder.Dict($"{string.Join(' ', operands)} {op}"))
        .Array[0, 1 + 1].Select(static entries => (byte[])[.. entries.SelectMany(static entry => entry)]);

    /// <summary>Gets a font.</summary>
    private static Gen<CffFontSpec> Fonts { get; } = Gen.Select(
        Program.Array[1, MostPrograms],
        Program.Array[0, MostPrograms],
        Gen.Select(Gen.Int[-Far, Far], Gen.Int[-Far, Far], Program.Array[0, MostPrograms]).Array[1, 1 + 1],
        Gen.Select(Gen.Bool, Selection),
        Gen.Select(Entries, Entries),
        static (glyphs, global, privates, cid, extras) => new CffFontSpec(
            [.. glyphs.Select(CharstringEncoder.Parse)],
            [.. global.Select(CharstringEncoder.Parse)],
            [.. privates.Select(static entry => new CffPrivateSpec(entry.Item1, entry.Item2, [.. entry.Item3.Select(CharstringEncoder.Parse)]))],
            cid.Item1,
            cid.Item2,
            extras.Item1,
            extras.Item2));

    /// <summary>Verifies any font, damaged or not, decodes its glyphs or fails as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFont_DecodesOrFailsAsBadFont()
    {
        var checkedCases = 0;
        var damage = Gen.Select(Gen.Int, Gen.Byte).Array[0, 1 + 1];
        Gen.Select(Fonts, damage, Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, Far]))).Sample(
            (spec, changes, keep) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bytes = CffFontBuilder.Build(spec);
                foreach (var (at, value) in changes)
                {
                    bytes[(at & int.MaxValue) % bytes.Length] = value;
                }

                return Decodes(bytes.AsMemory(0, Math.Min(keep, bytes.Length)), spec.CharStrings.Length);
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any number of subroutines gives one of the three biases, larger for more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySubroutineCount_HasABias()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, ushort.MaxValue], Gen.Int[0, ushort.MaxValue]).Sample((first, second) =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var bias = Type2Interpreter.Bias(first);
            return bias >= SubrBias && (first <= second ? bias <= Type2Interpreter.Bias(second) : bias >= Type2Interpreter.Bias(second));
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any dictionary entry keeps the operands there is room for, in order, and no more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDictionaryEntry_KeepsTheOperandsThatFit()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-SmallIntReach, SmallIntReach].Array[0, MostEntries], Gen.Int[0, MostEntries]).Sample((values, capacity) =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var dict = new byte[values.Length + 1];
            for (var i = 0; i < values.Length; i++)
            {
                dict[i] = (byte)(SmallIntBias + values[i]);
            }

            dict[^1] = CharStringsOperator;
            var operands = new double[capacity];
            var reader = new CffDictReader(dict, operands);
            var read = reader.TryRead(out var op);
            var kept = Math.Min(values.Length, capacity);
            return read && op == CharStringsOperator && reader.Count == kept
                && operands.AsSpan(0, kept).SequenceEqual(Array.ConvertAll(values[..kept], static value => (double)value));
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any subroutine offset is added when it stays inside the data and refused as a bad font otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySubroutineOffset_StaysInsideTheDataOrIsRefused()
    {
        var checkedCases = 0;
        var offset = Gen.OneOf(Gen.Int, Gen.Int[-1, MostData + 1]);
        Gen.Select(Gen.Int[0, MostData], offset, offset).Sample((length, at, relative) =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var fits = at >= 0 && relative >= 0 && (long)at + relative <= length;
            try
            {
                return CffPrivate.RelativeOffset(new byte[length], at, relative) == at + relative && fits;
            }
            catch (FontFormatException)
            {
                return !fits;
            }
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies an index or a font selection at any offset reads or fails as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOffset_ReadsAnIndexOrASelectionOrFailsAsBadFont()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Byte.Array[0, Near], Gen.Int[-MostPrograms, Near], Gen.Int[0, MostCommands], Gen.Int[0, MostPrograms]).Sample(
            (bytes, offset, glyphs, fonts) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    var index = CffIndex.Read(bytes, offset, out var end);
                    return index.Count >= 0 && end <= bytes.Length + 1 + 1;
                }
                catch (FontFormatException)
                {
                    try
                    {
                        return CffFdSelect.Read(bytes, offset, glyphs, fonts).Length == glyphs;
                    }
                    catch (FontFormatException)
                    {
                        return true;
                    }
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies bytes that are no font, or hardly one, are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShortBytes_AreRefusedOrFailAsBadFont()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Frequency((FuzzCounts.Common, Gen.Const(1)), (FuzzCounts.Common, Gen.Int[0, byte.MaxValue])), Gen.Byte.Array[0, Near]).Sample(
            (version, rest) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    return !CffProgram.TryParse((byte[])[(byte)version, .. rest], out var program) || program.GlyphCount > 0;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any font matrix, however large or small its numbers, gives a number of units per em a font can have.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMatrix_GivesAUsableEm()
    {
        var checkedCases = 0;
        var number = Gen.OneOf("0", "1", "-1", "0.001", "0.0005", "1e-7", "1e5", "3", ".5");
        Gen.Select(number, number, Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            (scale, skew, cid, top, font) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var matrix = CffFontBuilder.Dict($"{scale} {skew} {skew} {scale} 0 0 matrix");
                var spec = CffFontSpec.Simple("endchar") with { IsCid = cid, TopExtras = top ? matrix : [], FontDictExtras = font ? matrix : [] };
                return CffProgram.TryParse(CffFontBuilder.Build(spec), out var program) && program.UnitsPerEm > 0 && float.IsFinite(program.UnitsPerEm);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Writes a number as a charstring does.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    private static string Invariant(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Reads a font and decodes every glyph and width, and one past the last.</summary>
    /// <param name="bytes">The font.</param>
    /// <param name="glyphs">The glyphs it was built with.</param>
    /// <returns><see langword="true"/> when it read, or failed only as a bad font.</returns>
    private static bool Decodes(ReadOnlyMemory<byte> bytes, int glyphs)
    {
        try
        {
            if (!CffProgram.TryParse(bytes, out var program) || !Draws(bytes, glyphs))
            {
                return true;
            }

            var sink = new RecordingOutlineSink();
            for (var glyph = 0; glyph <= glyphs; glyph++)
            {
                program.DecodeGlyph(glyph, ref sink);
                _ = program.GetAdvanceWidth(glyph);
            }

            return program.UnitsPerEm > 0 && float.IsFinite(program.UnitsPerEm);
        }
        catch (FontFormatException)
        {
            return true;
        }
    }

    /// <summary>Draws every glyph of the font as a face, which keeps what it can of a damaged one.</summary>
    /// <param name="cff">The CFF font.</param>
    /// <param name="glyphs">The glyphs it was built with.</param>
    /// <returns><see langword="true"/> when every advance is a number.</returns>
    private static bool Draws(ReadOnlyMemory<byte> cff, int glyphs)
    {
        var font = SfntBuilder.Build(SfntBuilder.Otto, SfntTable.From("head", TestFonts.Head), new("CFF ", cff.ToArray()));
        if (FontFace.Open(font, 0) is not { } face)
        {
            return true;
        }

        var outlines = new ImagePath();
        var finite = true;
        for (var glyph = 0; glyph <= glyphs; glyph++)
        {
            face.DrawGlyph(glyph, SubrBias, new(0, 0), outlines);
            finite &= !float.IsNaN(face.Advance(glyph, SubrBias));
        }

        return finite;
    }
}
