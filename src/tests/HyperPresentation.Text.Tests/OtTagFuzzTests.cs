// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Packs any text into a four-byte tag and checks it against a plain loop.</summary>
public sealed class OtTagFuzzTests
{
    /// <summary>The length of a tag.</summary>
    private const int TagLength = 4;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The last character a tag keeps as it is.</summary>
    private const char LastKept = '~';

    /// <summary>Verifies any text packs to the tag a plain loop makes: the first four characters, padded with spaces, and a character above the tilde as a space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_PacksLikeAPlainLoop()
    {
        var cases = new CaseCount();
        Gen.Char[char.MinValue, char.MaxValue].Array[0, FuzzValues.ListLength].Sample(
            text =>
            {
                _ = cases.Add();
                var expected = 0U;
                for (var i = 0; i < TagLength; i++)
                {
                    var c = i < text.Length ? text[i] : ' ';
                    expected = (expected * (1U << ByteBits)) + (c <= LastKept ? c : ' ');
                }

                return OtTag.Of(text) == expected && OtTag.Of(new string(text).AsSpan()) == expected;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the tag of text of letters unpacks, byte by byte, to the same letters, and extra characters are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFourLetters_UnpackToTheSameLetters()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Char['A', 'z'].Array[TagLength], Gen.Char.Array[0, FuzzValues.ListLength]).Sample(
            (letters, extra) =>
            {
                _ = cases.Add();
                var tag = OtTag.Of(letters);
                char[] unpacked = [(char)(tag >> 24), (char)((tag >> 16) & 0xFF), (char)((tag >> ByteBits) & 0xFF), (char)(tag & 0xFF)];
                return unpacked.AsSpan().SequenceEqual(letters) && OtTag.Of([.. letters, .. extra]) == tag;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
