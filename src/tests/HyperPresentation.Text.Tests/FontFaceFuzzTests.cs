// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Reads damaged fonts: the bundled faces and small built ones, cut short and with bytes changed, most often in the table directory and
/// the tables' heads. The fallback fonts are read from the system's font folders, so a damaged file there must be refused or read
/// without failing: every face read must then measure, shape and draw any text at any size without an exception escaping.
/// </summary>
public sealed class FontFaceFuzzTests
{
    /// <summary>The most bytes changed in one font.</summary>
    private const int MostChanges = 8;

    /// <summary>The bytes at the front of a font that hold its table directory and the heads of its first tables.</summary>
    private const int FrontBytes = 512;

    /// <summary>The side of the coverage buffer drawn into.</summary>
    private const int BufferSide = 64;

    /// <summary>Opaque black, the colour the damaged glyphs are filled in.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>Where the text sits in the coverage buffer.</summary>
    private const float Baseline = BufferSide / 2F;

    /// <summary>The largest size tried, in pixels per em.</summary>
    private const float LargestSize = 200;

    /// <summary>The longest text tried.</summary>
    private const int LongestText = 16;

    /// <summary>Gets the fonts damaged: every bundled face, and built fonts with simple and curved outlines in both outline formats.</summary>
    private static byte[][] Fonts { get; } =
    [
        .. typeof(BundledFaces).Assembly.GetManifestResourceNames()
            .Where(static name => name.EndsWith(".ttf.z", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(static name => BundledFaces.Unpack(name)!),
        TestFonts.Minimal("0 0 500 700", "0 0 300 300"),
        TestFonts.CurvedCff(),
    ];

    /// <summary>Gets a damaged font: one of the fonts, perhaps cut short, with a few bytes changed.</summary>
    private static Gen<byte[]> Damaged { get; } =
        from font in Gen.Int[0, Fonts.Length - 1].Select(static index => Fonts[index])
        from cut in Gen.Frequency((FuzzCounts.Common, Gen.Const(int.MaxValue)), (FuzzCounts.Rare, Gen.Int[0, font.Length]))
        from places in Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Math.Min(FrontBytes, font.Length) - 1]), (FuzzCounts.Common, Gen.Int[0, font.Length - 1])).Array[0, MostChanges]
        from bytes in Gen.Byte.Array[MostChanges]
        select Damage(font, cut, places, bytes);

    /// <summary>Gets text: hostile fragments, any characters including lone surrogates, and a mix of scripts.</summary>
    private static Gen<string> Texts { get; } = Gen.Frequency(
        (FuzzCounts.Common, FuzzValues.Text.Select(static text => text ?? string.Empty)),
        (FuzzCounts.Common, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, LongestText]),
        (FuzzCounts.Common, Gen.OneOf("Hello", "مرحبا", "שלום", "नमस्ते", "こんにちは", "ကမ္ဘာ", "e\u0301", "fi ffl", "\u200d\u200c")));

    /// <summary>Gets sizes, ordinary and not.</summary>
    private static Gen<float> Sizes { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Float[0, LargestSize]),
        (FuzzCounts.Rare, Gen.OneOf(float.NaN, float.PositiveInfinity, -1F, 0F, float.MaxValue, float.Epsilon)));

    /// <summary>
    /// Verifies that any damaged font is refused or read, and that a face read measures, shapes and draws any text at any size
    /// without failing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyDamagedFont_IsRefusedOrUsable()
    {
        var checkedCases = 0;
        Gen.Select(Damaged, Gen.Int[-1, 2], Texts, Sizes).Sample(
            (font, index, text, size) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                _ = FontFace.FaceCount(font);
                if (FontFace.Open(font, index) is not { } face)
                {
                    return;
                }

                Use(face, text, size);
            },
            iter: FuzzCounts.CostlyIterations,
            print: static fuzz => $"font of {fuzz.Item1.Length} bytes, face {fuzz.Item2}, text \"{fuzz.Item3}\", size {fuzz.Item4}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Measures, shapes and draws a text with a face, as the text painter does.</summary>
    /// <param name="face">The face.</param>
    /// <param name="text">The text.</param>
    /// <param name="size">The size in pixels per em.</param>
    private static void Use(FontFace face, string text, float size)
    {
        _ = face.Ascent(size);
        _ = face.Descent(size);
        _ = face.HasAll(text);
        foreach (var rune in text.EnumerateRunes())
        {
            _ = face.Has(rune);
        }

        _ = face.Measure(text, size);
        face.Shape(text, []);
        var outlines = new ImagePath();
        face.Draw(text, size, new(0, Baseline), outlines);

        // Filling the outlines of damaged glyphs must not throw either, whatever points they hold.
        var pixels = new byte[BufferSide * BufferSide * sizeof(uint)];
        _ = GlyphPixels.Write(new(pixels, BufferSide, BufferSide, BufferSide * sizeof(uint)), new(outlines, Opaque));
    }

    /// <summary>Damages a copy of a font.</summary>
    /// <param name="font">The font.</param>
    /// <param name="cut">The length to cut it to, when shorter than the font.</param>
    /// <param name="places">The places of the bytes to change.</param>
    /// <param name="bytes">The bytes to put there.</param>
    /// <returns>The damaged copy.</returns>
    private static byte[] Damage(byte[] font, int cut, int[] places, byte[] bytes)
    {
        var damaged = font[..Math.Min(cut, font.Length)];
        for (var index = 0; index < places.Length; index++)
        {
            if (places[index] < damaged.Length)
            {
                damaged[places[index]] = bytes[index];
            }
        }

        return damaged;
    }
}
