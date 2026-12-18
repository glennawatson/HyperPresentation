// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the CFF top dictionary reader dictionaries of any offsets, negative offsets and damaged dictionaries.</summary>
public sealed class CffTopDictFuzzTests
{
    /// <summary>The largest offset or number written into a dictionary.</summary>
    private const int Largest = 60_000;

    /// <summary>The most numbers a generated damaged dictionary is made from.</summary>
    private const int MostEntries = 6;

    /// <summary>The mask with every operator of the offsets test present.</summary>
    private const int AllOperators = 63;

    /// <summary>The bit of the character strings operator.</summary>
    private const int CharStringsBit = 0;

    /// <summary>The bit of the charset operator.</summary>
    private const int CharsetBit = 1;

    /// <summary>The bit of the encoding operator.</summary>
    private const int EncodingBit = 2;

    /// <summary>The bit of the private dictionary operator.</summary>
    private const int PrivateBit = 3;

    /// <summary>The bit of the font dictionary array operator.</summary>
    private const int FdArrayBit = 4;

    /// <summary>The bit of the font dictionary selection operator.</summary>
    private const int FdSelectBit = 5;

    /// <summary>Verifies every offset a dictionary names is read, and each one it leaves out keeps its default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOffsets_AreReadAndOthersKeepTheirDefaults()
    {
        var cases = new CaseCount();
        var offset = Gen.Int[0, Largest];
        var operators = Gen.Int[0, AllOperators];
        Gen.Select(offset, offset, offset, offset, offset, operators, static (first, second, third, fourth, fifth, present) =>
            new OffsetsCase(first, second, third, fourth, fifth, present)).Sample(
            made =>
            {
                _ = cases.Add();
                var text = string.Concat(
                    Has(made.Present, CharStringsBit) ? $"{Text(made.CharStrings)} charstrings " : string.Empty,
                    Has(made.Present, CharsetBit) ? $"{Text(made.Charset)} charset " : string.Empty,
                    Has(made.Present, EncodingBit) ? $"{Text(made.Encoding)} encoding " : string.Empty,
                    Has(made.Present, PrivateBit) ? $"{Text(made.Size)} {Text(made.Start)} private " : string.Empty,
                    Has(made.Present, FdArrayBit) ? $"{Text(made.Start)} fdarray " : string.Empty,
                    Has(made.Present, FdSelectBit) ? $"{Text(made.Size)} fdselect" : string.Empty);
                var top = CffTopDict.Read(CffFontBuilder.Dict(text));
                var none = CffTopDict.Default;
                return top.CharStrings == (Has(made.Present, CharStringsBit) ? made.CharStrings : none.CharStrings)
                    && top.Charset == (Has(made.Present, CharsetBit) ? made.Charset : none.Charset)
                    && top.Encoding == (Has(made.Present, EncodingBit) ? made.Encoding : none.Encoding)
                    && top.PrivateSize == (Has(made.Present, PrivateBit) ? made.Size : none.PrivateSize)
                    && top.PrivateOffset == (Has(made.Present, PrivateBit) ? made.Start : none.PrivateOffset)
                    && top.FdArray == (Has(made.Present, FdArrayBit) ? made.Start : none.FdArray)
                    && top.FdSelect == (Has(made.Present, FdSelectBit) ? made.Size : none.FdSelect)
                    && !top.IsCid && top.Matrix is null;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a negative offset in any of the dictionary's offset operators is refused as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNegativeOffset_IsRefusedAsABadFont()
    {
        var cases = new CaseCount();
        string[] operators = ["charstrings", "charset", "encoding", "private", "fdarray", "fdselect"];
        Gen.Select(Gen.Int[-Largest, -1], Gen.Int[0, operators.Length - 1]).Sample(
            (negative, which) =>
            {
                _ = cases.Add();
                var dict = CffFontBuilder.Dict($"{Text(negative)} {operators[which]}");
                try
                {
                    _ = CffTopDict.Read(dict);
                    return false;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the font box is read with its corners in order, whichever order the dictionary lists them in, and the matrix is read when it has six numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBoxAndMatrix_AreReadFromTheDictionary()
    {
        var cases = new CaseCount();
        var number = Gen.Int[-Largest, Largest];
        Gen.Select(number, number, number, number, Gen.Bool, Gen.Bool).Sample(
            (x1, y1, x2, y2, cid, matrix) =>
            {
                _ = cases.Add();
                var text = string.Concat(
                    $"{Text(x1)} {Text(y1)} {Text(x2)} {Text(y2)} bbox ",
                    cid ? "1 2 3 ros " : string.Empty,
                    matrix ? $"{Text(x1)} {Text(y1)} {Text(x2)} {Text(y2)} {Text(x1)} {Text(y1)} matrix" : string.Empty);
                var top = CffTopDict.Read(CffFontBuilder.Dict(text));
                var expected = FontBounds.FromCorners(x1, y1, x2, y2);
                var matrixMatches = matrix
                    ? top.Matrix is { } read && read == new FontMatrix(x1, y1, x2, y2, x1, y1)
                    : top.Matrix is null;
                return top.BoundingBox == expected && top.IsCid == cid && matrixMatches;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies damaged dictionaries are read or fail as a bad font, and nothing else is thrown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedDictionary_IsReadOrFailsAsABadFont()
    {
        var cases = new CaseCount();
        var valid = Gen.Int[0, Largest].Array[1, MostEntries].Select(static values =>
            CffFontBuilder.Dict($"{Text(values[0])} charstrings {Text(values[^1])} {Text(values[0])} private {Text(values[0])} {Text(values[^1])} {Text(values[0])} {Text(values[^1])} bbox"));
        DamagedBytes.Of(valid).Sample(
            data =>
            {
                _ = cases.Add();
                try
                {
                    var top = CffTopDict.Read(data);
                    return top.BoundingBox.Left <= top.BoundingBox.Right;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1));

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a top dictionary is compared by its fields, and the default one has none of them set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFields_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzValues.Int, FuzzValues.Int, Gen.Bool).Sample(
            (first, second, cid) =>
            {
                _ = cases.Add();
                var top = new CffTopDict(first, second, first, second, first, second, first, cid, null, default);
                var copy = new CffTopDict(first, second, first, second, first, second, first, cid, null, default);
                return top == copy && top.GetHashCode() == copy.GetHashCode() && top != top with { IsCid = !cid }
                    && CffTopDict.Default.Matrix is null && !CffTopDict.Default.IsCid && CffTopDict.Default.CharStrings < 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Tells whether a bit of a mask is set.</summary>
    /// <param name="mask">The mask.</param>
    /// <param name="bit">The bit.</param>
    /// <returns><see langword="true"/> when it is set.</returns>
    private static bool Has(int mask, int bit) => ((mask >> bit) & 1) != 0;

    /// <summary>Writes a number as dictionary text.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The numbers and the choice of operators of one dictionary.</summary>
    /// <param name="CharStrings">The character strings offset.</param>
    /// <param name="Charset">The charset offset.</param>
    /// <param name="Encoding">The encoding offset.</param>
    /// <param name="Size">The private dictionary size, and the selection offset.</param>
    /// <param name="Start">The private dictionary offset, and the array offset.</param>
    /// <param name="Present">The operators in the dictionary, one bit each.</param>
    private sealed record OffsetsCase(int CharStrings, int Charset, int Encoding, int Size, int Start, int Present);
}
