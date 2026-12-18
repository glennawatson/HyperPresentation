// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks every named sfnt tag against the four letters the specification gives it, and the checksum numbers of the head table.</summary>
public sealed class SfntTagsFuzzTests
{
    /// <summary>The offset of the checksum adjustment in the head table, from the specification.</summary>
    private const int AdjustmentOffset = 8;

    /// <summary>The magic number the whole font's checksum must add up to, from the specification.</summary>
    private const uint MagicNumber = 0xB1B0AFBA;

    /// <summary>Verifies each named tag is its four letters read as one big-endian number, and the tags are all different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNamedTag_IsItsFourLettersAsOneNumber()
    {
        var cases = new CaseCount();
        NamedTag[] tags =
        [
            new("\0\u0001\0\0", SfntTags.VersionOne), new("true", SfntTags.VersionTrue), new("OTTO", SfntTags.VersionOtto), new("ttcf", SfntTags.Collection),
            new("head", SfntTags.Head), new("hhea", SfntTags.Hhea), new("hmtx", SfntTags.Hmtx), new("maxp", SfntTags.Maxp),
            new("loca", SfntTags.Loca), new("glyf", SfntTags.Glyf), new("cmap", SfntTags.Cmap), new("OS/2", SfntTags.Os2),
            new("post", SfntTags.Post), new("name", SfntTags.Name), new("GSUB", SfntTags.Gsub), new("GPOS", SfntTags.Gpos),
            new("GDEF", SfntTags.Gdef), new("kern", SfntTags.Kern), new("CFF ", SfntTags.Cff), new("CFF2", SfntTags.Cff2),
            new("fvar", SfntTags.Fvar), new("cvt ", SfntTags.Cvt), new("fpgm", SfntTags.Fpgm), new("prep", SfntTags.Prep),
            new("vhea", SfntTags.Vhea), new("vmtx", SfntTags.Vmtx), new("VORG", SfntTags.Vorg), new("EBDT", SfntTags.Ebdt),
            new("CBDT", SfntTags.Cbdt),
        ];
        var distinct = tags.Select(static tag => tag.Value).Distinct().Count() == tags.Length;
        Gen.Int[0, tags.Length - 1].Sample(
            pick =>
            {
                _ = cases.Add();
                var tag = tags[pick];
                return distinct && tag.Value == BinaryPrimitives.ReadUInt32BigEndian(Encoding.Latin1.GetBytes(tag.Text));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the table tags the font reader names agree with the tags the shaper names, and the head checksum numbers are the specification's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTableTag_IsTheSameInTheReaderAndTheShaper()
    {
        var cases = new CaseCount();
        Gen.Int[0, 1].Sample(
            which =>
            {
                _ = cases.Add();
                return which >= 0 && SfntDirectory.Head == SfntTags.Head && SfntDirectory.Maxp == SfntTags.Maxp && SfntDirectory.Hhea == SfntTags.Hhea
                    && SfntDirectory.Hmtx == SfntTags.Hmtx && SfntDirectory.Loca == SfntTags.Loca && SfntDirectory.Glyf == SfntTags.Glyf
                    && SfntDirectory.Cmap == SfntTags.Cmap && SfntDirectory.Post == SfntTags.Post && SfntDirectory.Os2 == SfntTags.Os2
                    && SfntDirectory.Cff == SfntTags.Cff && SfntTags.HeadChecksumAdjustment == AdjustmentOffset && SfntTags.ChecksumMagic == MagicNumber;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>A tag and the four characters it is made of.</summary>
    /// <param name="Text">The four characters.</param>
    /// <param name="Value">The tag.</param>
    private sealed record NamedTag(string Text, uint Value);
}
