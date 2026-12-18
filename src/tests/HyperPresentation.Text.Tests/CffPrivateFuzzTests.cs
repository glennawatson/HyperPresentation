// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the CFF private dictionary reader dictionaries of any widths, damaged dictionaries and any sizes and offsets.</summary>
public sealed class CffPrivateFuzzTests
{
    /// <summary>The largest width written into a dictionary.</summary>
    private const int Widest = 3_000;

    /// <summary>The bytes before the dictionary in the data.</summary>
    private const int Lead = 4;

    /// <summary>The most bytes of generated data.</summary>
    private const int MostBytes = 12;

    /// <summary>Verifies the default and nominal widths a dictionary holds are the ones read, and a dictionary without them gives zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWidths_AreReadFromTheDictionary()
    {
        var cases = new CaseCount();
        var width = Gen.Int[-Widest, Widest];
        Gen.Select(width, width, Gen.Bool, Gen.Bool).Sample(
            (defaultWidth, nominalWidth, hasDefault, hasNominal) =>
            {
                _ = cases.Add();
                var text = string.Concat(
                    hasDefault ? $"{defaultWidth.ToString(CultureInfo.InvariantCulture)} defaultwidth " : string.Empty,
                    hasNominal ? $"{nominalWidth.ToString(CultureInfo.InvariantCulture)} nominalwidth" : string.Empty);
                var dict = CffFontBuilder.Dict(text);
                byte[] data = [.. new byte[Lead], .. dict];
                var read = CffPrivate.Read(data, dict.Length, Lead);
                return (dict.Length == 0 ? read == default : read.Subrs.Count == 0)
                    && FuzzFloats.Near(read.DefaultWidth, hasDefault ? defaultWidth : 0)
                    && FuzzFloats.Near(read.NominalWidth, hasNominal ? nominalWidth : 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any size and offset over damaged dictionaries is read or fails as a bad font, and a size of nothing is an empty dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedDictionary_IsReadOrFailsAsABadFont()
    {
        var cases = new CaseCount();
        var valid = Gen.Int[0, Widest].Select(static subrs => CffFontBuilder.Dict($"{subrs.ToString(CultureInfo.InvariantCulture)} subrs 5 defaultwidth"));
        Gen.Select(DamagedBytes.Of(valid), FuzzValues.Int, FuzzValues.Int).Sample(
            (data, size, offset) =>
            {
                _ = cases.Add();
                try
                {
                    var read = CffPrivate.Read(data, size, offset);
                    return size != 0 || read == default;
                }
                catch (FontFormatException)
                {
                    return size != 0;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1));

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a subroutine offset is added to the dictionary's offset only when both lie inside the data, and is otherwise refused as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRelativeOffset_IsAddedInsideTheDataOrRefusedAsABadFont()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], FuzzValues.Int, FuzzValues.Int).Sample(
            (data, offset, relative) =>
            {
                _ = cases.Add();
                var valid = relative >= 0 && offset >= 0 && offset <= data.Length && relative <= data.Length - offset;
                try
                {
                    return CffPrivate.RelativeOffset(data, offset, relative) == offset + relative && valid;
                }
                catch (FontFormatException)
                {
                    return !valid;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a private dictionary keeps its three parts and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var width = Gen.Int[-Widest, Widest].Select(static value => (float)value);
        Gen.Select(FuzzValues.Int, width, width).Sample(
            (count, defaultWidth, nominalWidth) =>
            {
                _ = cases.Add();
                var subrs = new CffIndex(count, 1, 0, 0);
                var value = new CffPrivate(subrs, defaultWidth, nominalWidth);
                var copy = new CffPrivate(subrs, defaultWidth, nominalWidth);
                return value.Subrs == subrs && FuzzFloats.Near(value.DefaultWidth, defaultWidth) && FuzzFloats.Near(value.NominalWidth, nominalWidth)
                    && value == copy && value.GetHashCode() == copy.GetHashCode() && value != value with { NominalWidth = nominalWidth + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
