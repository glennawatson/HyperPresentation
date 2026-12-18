// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks how the bake tells a vector from a picture and finds the colour of text in a vector.</summary>
public sealed class SvgTextTests
{
    /// <summary>The first byte of a gzip stream.</summary>
    private const byte GzipFirst = 0x1F;

    /// <summary>The second byte of a gzip stream.</summary>
    private const byte GzipSecond = 0x8B;

    /// <summary>The most bytes of noise in a fuzzer.</summary>
    private const int MostBytes = 40;

    /// <summary>Verifies that documents, gzip streams and documents after a byte order mark or space are vectors, and nothing else is.</summary>
    /// <param name="text">The bytes as text, written one byte a character.</param>
    /// <param name="expected">Whether it is a vector.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("<svg/>", true)]
    [Arguments("  \n\t<?xml version=\"1.0\"?>", true)]
    [Arguments("ï»¿<svg/>", true)]
    [Arguments("\u001f\u008b", true)]
    [Arguments("\u001f", false)]
    [Arguments("\u0089PNG", false)]
    [Arguments("", false)]
    [Arguments("   ", false)]
    [Arguments("ï»¿", false)]
    public async Task IsSvg_FindsVectors(string text, bool expected)
    {
        byte[] bytes = [.. text.Select(static character => (byte)character)];

        await Assert.That(SvgText.IsSvg(bytes)).IsEqualTo(expected);
    }

    /// <summary>Verifies that the colour of the text is found whatever its case, and made black in every place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentColor_IsFoundAndMadeBlack()
    {
        byte[] svg = [.. "<path fill=\"currentColor\" stroke=\"CURRENTCOLOR\"/>"u8];

        await Assert.That(SvgText.UsesCurrentColor(svg)).IsTrue();
        await Assert.That(SvgText.UsesCurrentColor("<path fill=\"#fff\"/>"u8)).IsFalse();
        await Assert.That(Encoding.UTF8.GetString(SvgText.BlackenCurrentColor(svg))).IsEqualTo("<path fill=\"#000000\" stroke=\"#000000\"/>");
    }

    /// <summary>Fuzzes the checks: any bytes are a vector or not, and a document that is made black no longer uses the colour of the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Checks_AnyBytes_NeverThrow() =>
        Gen.Byte.Array[0, MostBytes].Sample(
            static bytes =>
            {
                _ = SvgText.IsSvg(bytes);
                if (SvgText.UsesCurrentColor(SvgText.BlackenCurrentColor(bytes)))
                {
                    throw new InvalidOperationException("The colour of the text is left in the document.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the check for gzip: any bytes that start as a gzip stream are vectors.</summary>
    [Test]
    [Category("Fuzz")]
    public void IsSvg_AnyGzipStart_IsAVector() =>
        Gen.Byte.Array[0, MostBytes].Sample(
            static rest =>
            {
                if (!SvgText.IsSvg([GzipFirst, GzipSecond, .. rest]))
                {
                    throw new InvalidOperationException("A gzip stream was not taken for a vector.");
                }
            },
            iter: FuzzCounts.Iterations);
}
