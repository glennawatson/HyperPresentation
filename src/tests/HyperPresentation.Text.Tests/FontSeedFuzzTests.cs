// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.Json;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Shapes, measures and draws text with seed fonts — built fonts that carry every kind of layout table the reader takes, and the
/// bundled faces — after changing their bytes, their text and the shaping options. Nothing may throw, and every glyph must name a
/// character of the text.
/// </summary>
public sealed class FontSeedFuzzTests
{
    /// <summary>The most bytes changed in one font.</summary>
    private const int MostChanges = 4;

    /// <summary>The most characters put into one text.</summary>
    private const int MostInsertions = 12;

    /// <summary>The range of the numbers places and picks are made from.</summary>
    private const int Choices = 100_000;

    /// <summary>The size text is drawn at.</summary>
    private const float Size = 24;

    /// <summary>The script blocks and odd characters text is made from, as first and last code points.</summary>
    private static readonly CodeRange[] Blocks =
    [
        new(0x0020, 0x007E), new(0x00A0, 0x036F), new(0x0590, 0x05FF), new(0x0600, 0x06FF), new(0x0700, 0x074F), new(0x0750, 0x077F),
        new(0x07C0, 0x07FF), new(0x08A0, 0x08FF), new(0x0900, 0x097F), new(0x0980, 0x09FF), new(0x0A00, 0x0A7F), new(0x0A80, 0x0AFF),
        new(0x0B00, 0x0B7F), new(0x0B80, 0x0BFF), new(0x0C00, 0x0C7F), new(0x0C80, 0x0CFF), new(0x0D00, 0x0D7F), new(0x0D80, 0x0DFF),
        new(0x0E00, 0x0E7F), new(0x0E80, 0x0EFF), new(0x0F00, 0x0FFF), new(0x1000, 0x109F), new(0x1100, 0x11FF), new(0x1700, 0x177F),
        new(0x1780, 0x17FF), new(0x1800, 0x18AF), new(0x1900, 0x1AAF), new(0x1B00, 0x1C7F), new(0x2000, 0x206F), new(0x25CC, 0x25CC),
        new(0x3000, 0x30FF), new(0x4E00, 0x4E40), new(0xA800, 0xABFF), new(0xAC00, 0xAC40), new(0xD7B0, 0xD7FF), new(0xD800, 0xDFFF),
        new(0xFB00, 0xFEFF), new(0x10A00, 0x10A5F), new(0x10D00, 0x10D3F), new(0x11000, 0x1107F), new(0x11100, 0x1114F),
        new(0x11300, 0x1137F), new(0x1E900, 0x1E95F), new(0x1F300, 0x1F320),
    ];

    /// <summary>The scripts a caller may name.</summary>
    private static readonly string?[] Scripts =
    [
        null, "Latn", "Arab", "Syrc", "Hebr", "Deva", "Beng", "Guru", "Gujr", "Orya", "Taml", "Telu", "Knda", "Mlym", "Sinh", "Thai", "Laoo",
        "Tibt", "Mymr", "Hang", "Khmr", "Mong", "Nkoo", "Cyrl", "Grek", "Hani", "Zzzz", "x",
    ];

    /// <summary>The languages a caller may name.</summary>
    private static readonly string?[] Languages = [null, "en", "ar", "ur", "fa", "hi", "mr", "sr", "tr", "ro", "zh-Hant", "zh-Hans", "ja", "ko", "x-hbscabc", "q", string.Empty];

    /// <summary>The features a caller may turn on or off.</summary>
    private static readonly string[] Features = ["liga", "kern", "smcp", "aalt", "salt", "vert", "vrt2", "calt", "ccmp", "mark", "mkmk", "curs", "dist", "rlig", "test"];

    /// <summary>Gets one character, from any block.</summary>
    private static Gen<int> Characters { get; } = Gen.Select(Gen.Int[0, Blocks.Length - 1], Gen.Int[0, Choices], static (block, pick) =>
        Blocks[block].First + (pick % (Blocks[block].Last - Blocks[block].First + 1)));

    /// <summary>Gets one byte change.</summary>
    private static Gen<ByteChange> Changes { get; } = Gen.Select(Gen.Int[0, Choices], Gen.Byte, static (place, value) => new ByteChange(place, value));

    /// <summary>Gets shaping options.</summary>
    private static Gen<ShapingOptions> Options { get; } = Gen.Select(
        Gen.Enum<WritingMode>(),
        Gen.Enum<TextDirection>(),
        Gen.Int[0, Scripts.Length - 1],
        Gen.Int[0, Languages.Length - 1],
        Gen.Select(Gen.Int[0, Features.Length - 1], Gen.Int[0, 3], static (tag, value) => new FontFeature(Features[tag], value)).Array[0, 3],
        static (mode, direction, script, language, features) => new ShapingOptions(mode)
        {
            Direction = direction,
            Script = Scripts[script],
            Language = Languages[language],
            Features = features.Length == 0 ? null : features,
        });

    /// <summary>Verifies every seed font with every seed text, then changed fonts and texts with any options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySeedFontAndText_ShapesWithoutFailing()
    {
        var seeds = Load();
        var broken = 0;
        foreach (var seed in seeds)
        {
            foreach (var text in seed.Texts)
            {
                if (!Use(seed.Data, text, ShapingOptions.Default))
                {
                    broken++;
                }
            }
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[0, seeds.Length - 1], Gen.Int[0, Choices], Characters.Array[0, MostInsertions], Changes.Array[0, MostChanges], Options).Sample(
            (font, pick, inserted, changes, options) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var seed = seeds[font];
                var text = Edit(seed.Texts.IsEmpty ? string.Empty : seed.Texts[pick % seed.Texts.Length], pick, inserted);
                var data = seed.Data.ToArray();

                // Most runs keep the font as it is, so the text reaches the shapers through working tables.
                if (pick % MostChanges == 0)
                {
                    foreach (var change in changes)
                    {
                        data[change.Place % data.Length] = change.Value;
                    }
                }

                return Use(data, text, options);
            },
            iter: FuzzCounts.Iterations,
            print: static fuzz => $"font {fuzz.Item1}, pick {fuzz.Item2}, inserted {Hex(fuzz.Item3)}, {fuzz.Item5}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(broken).IsEqualTo(0);
    }

    /// <summary>Writes code points in hex.</summary>
    /// <param name="values">The code points.</param>
    /// <returns>The text.</returns>
    private static string Hex(int[] values) => string.Join(' ', values.Select(static value => value.ToString("X4", CultureInfo.InvariantCulture)));

    /// <summary>Puts characters into a seed text, or replaces it with them.</summary>
    /// <param name="text">The seed text.</param>
    /// <param name="pick">Chooses where they go.</param>
    /// <param name="inserted">The code points; surrogate values stay alone.</param>
    /// <returns>The text.</returns>
    private static string Edit(string text, int pick, int[] inserted)
    {
        var added = new StringBuilder();
        foreach (var value in inserted)
        {
            _ = value is >= 0xD800 and <= 0xDFFF ? added.Append((char)value) : added.Append(char.ConvertFromUtf32(value));
        }

        return (pick % (1 + 1 + 1)) switch
        {
            0 => added.ToString(),
            1 => string.Concat(text.AsSpan(0, pick % (text.Length + 1)), added.ToString(), text.AsSpan(pick % (text.Length + 1))),
            _ => text,
        };
    }

    /// <summary>Shapes, measures and draws a text with a font.</summary>
    /// <param name="data">The font's bytes.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">The shaping options.</param>
    /// <returns><see langword="true"/> when the font was refused, or every glyph named a character of the text.</returns>
    private static bool Use(byte[] data, string text, ShapingOptions options)
    {
        if (FontFace.Open(data, 0) is not { } face)
        {
            return true;
        }

        var glyphs = new List<ShapedGlyph>();
        face.Shape(text, glyphs);
        _ = face.Measure(text, Size);
        face.Draw(text, Size, new(0, Size), new());
        foreach (var glyph in glyphs)
        {
            face.DrawGlyph(glyph.Glyph, Size, new(0, Size), new());
        }

        var shaped = new List<ShapedGlyph>();
        try
        {
            _ = new OpenTypeShaper(new ShapingFont(face.Program)).Shape(text, options, shaped);
        }
        catch (FontFormatException)
        {
            // A damaged layout table is refused; FontFace.Shape lays such text out one glyph per character.
            return true;
        }

        return shaped.TrueForAll(glyph => glyph.Cluster >= 0 && glyph.Cluster < text.Length);
    }

    /// <summary>Reads the seed fonts beside the tests, and the bundled faces.</summary>
    /// <returns>The seeds.</returns>
    private static ImmutableArray<FontSeed> Load()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Seeds", "font-seeds.json")));
        var seeds = ImmutableArray.CreateBuilder<FontSeed>();
        foreach (var font in document.RootElement.GetProperty("fonts").EnumerateArray())
        {
            var texts = font.GetProperty("texts").EnumerateArray()
                .Select(static units => Decode(units.GetString()!))
                .ToImmutableArray();
            seeds.Add(new(font.GetProperty("data").GetBytesFromBase64(), texts));
        }

        foreach (var name in BundledFontFiles.Names.Order(StringComparer.Ordinal))
        {
            seeds.Add(new(BundledFaces.Unpack(name)!, ["Office fifty AVATAR 1/2", "مرحبا بالعالم 123", "שלום", "हिन्दी क्षत्रिय"]));
        }

        return seeds.ToImmutable();
    }

    /// <summary>Reads a text written as its code units.</summary>
    /// <param name="units">The code units, separated by commas.</param>
    /// <returns>The text.</returns>
    private static string Decode(string units) =>
        string.Concat(units.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(static unit => (char)int.Parse(unit, CultureInfo.InvariantCulture)));

    /// <summary>A range of code points.</summary>
    /// <param name="First">The first.</param>
    /// <param name="Last">The last.</param>
    private sealed record CodeRange(int First, int Last);

    /// <summary>One byte written into a font.</summary>
    /// <param name="Place">Where, wrapped to the font's length.</param>
    /// <param name="Value">The byte.</param>
    private sealed record ByteChange(int Place, byte Value);

    /// <summary>A seed font and the texts it is shaped with.</summary>
    /// <param name="Data">The font's bytes.</param>
    /// <param name="Texts">The texts.</param>
    private sealed record FontSeed(byte[] Data, ImmutableArray<string> Texts);
}
