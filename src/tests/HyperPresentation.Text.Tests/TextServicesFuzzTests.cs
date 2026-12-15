// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Asks the bundled and system font lookups for any characters, over folders of good, damaged and unreadable fonts, and fills the
/// text caches past their room.
/// </summary>
public sealed class TextServicesFuzzTests
{
    /// <summary>The most characters in one question.</summary>
    private const int MostCharacters = 8;

    /// <summary>The size text is drawn at.</summary>
    private const int Size = 14;

    /// <summary>A text size whose run no surface can hold.</summary>
    private const int HugeSize = 1_000_000;

    /// <summary>The side of the frame text is drawn into.</summary>
    private const int FrameSide = 32;

    /// <summary>The kept runs and widths, after which the caches start again.</summary>
    private const int Capacity = 768;

    /// <summary>The characters without a font that are remembered, after which they are forgotten.</summary>
    private const int MissingLimit = 4096;

    /// <summary>The largest file that is read as a font.</summary>
    private const long LargestFile = 64L << 20;

    /// <summary>The first private use character, which no generated font has.</summary>
    private const int PrivateUse = 0x100000;

    /// <summary>Characters of the scripts bundled fonts cover, and some none has.</summary>
    private static readonly int[] Codes =
    [
        0x20, 0x41, 0xE9, 0x0394, 0x0416, 0x05D0, 0x0627, 0x0905, 0x0985, 0x0B95, 0x0E01, 0x0F40, 0x1000, 0x10D0, 0x1100, 0x13A0, 0x1780,
        0x2022, 0x2192, 0x2603, 0x3042, 0x4E00, 0xAC00, 0xE000, 0xFB01, 0x10000, 0x1F600, 0x2A700, 0x10FFFD,
    ];

    /// <summary>Gets a character, often one near the ones bundled fonts have.</summary>
    private static Gen<int> Characters { get; } = Gen.Select(
        Gen.Int[0, Codes.Length - 1],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Rare, Gen.Int[0, byte.MaxValue])),
        static (place, offset) => Rune.IsValid(Codes[place] + offset) ? Codes[place] + offset : Codes[place]);

    /// <summary>Gets a text of such characters.</summary>
    private static Gen<string> Texts { get; } = Characters.Array[0, MostCharacters].Select(static codes => string.Concat(codes.Select(char.ConvertFromUtf32)));

    /// <summary>Verifies the bundled fonts answer for any character, text and range, and refuse a range that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_FindsABundledFontOrNone()
    {
        var checkedCases = 0;
        var faces = new BundledScriptFonts();
        Gen.Select(Texts, Characters, Gen.Int[-1, Codes.Length + Codes.Length + Codes.Length], Gen.Byte.Array[0, MostCharacters]).Sample(
            (text, code, index, junk) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var found = faces.OpenFor(text);
                var single = faces.Open(code);
                return (found is null || found.Has(text.EnumerateRunes().First(static rune => !Rune.IsWhiteSpace(rune) && !Rune.IsControl(rune))))
                    && (single is null || single.Has(new(code)))
                    && BundledScriptFonts.OpenPacked(null) is null
                    && BundledScriptFonts.OpenPacked(junk) is null
                    && Range(faces, index);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any characters are found in folders of fonts, or are not, the same way each time they are asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCharacters_AreFoundInFontFoldersTheSameEachTime()
    {
        var checkedCases = 0;
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            Fill(folder.FullName);
            var shared = new FallbackFonts([folder.FullName, Path.Combine(folder.FullName, "missing")]);
            Characters.Array[1, MostCharacters].Sample(
                codes =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var fonts = new FallbackFonts([folder.FullName]);
                    foreach (var code in codes)
                    {
                        var rune = new Rune(code);
                        var first = fonts.Find(rune);
                        if (!ReferenceEquals(first, fonts.Find(rune)) || (first is not null && !first.Has(rune)))
                        {
                            return false;
                        }
                    }

                    return true;
                },
                iter: FuzzCounts.CostlyIterations);

            // More characters no font has than are remembered, so the memory starts again.
            Gen.Int[0, MissingLimit].Sample(
                start =>
                {
                    var none = true;
                    for (var code = PrivateUse + start; code <= PrivateUse + start + MissingLimit; code++)
                    {
                        none &= shared.Find(new(code)) is null;
                    }

                    return none;
                },
                iter: 1,
                threads: 1);
        }
        finally
        {
            folder.Delete(true);
        }

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the folders searched on every system come from the places given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPlaces_GiveFontFolders()
    {
        var checkedCases = 0;
        var place = Gen.String[Gen.Char.AlphaNumeric, 0, MostCharacters];
        Gen.Select(Gen.Bool, Gen.Bool, place, place, place).Sample((windows, mac, home, system, local) =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var folders = FallbackFonts.FontFolders(windows, mac, new(home, system, local));
            var expected = mac ? "/Library/Fonts" : "/usr/share/fonts";
            return folders.Length > 1 && folders.Contains(windows ? system : expected);
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the kept widths and runs stay right once there are more than are kept, with a painter and runs of their own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MoreTextsThanAreKept_MeasureTheSame()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Int[Capacity, Capacity + MostCharacters]).Sample(
            (text, count) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                backend.Resize(new(FrameSide, FrameSide));
                using var runs = new TextRuns(backend.Surfaces);
                using var painter = new FontTextPainter(backend.Surfaces);
                var style = new TextStyle(Size, TextWeight.Normal);
                var first = runs.Width(text, style);
                for (var number = 0; number <= count; number++)
                {
                    var other = number.ToString(CultureInfo.InvariantCulture);
                    _ = runs.Width(other, style);
                    _ = runs.Get(other, style, 0);
                }

                return runs.Width(text, style) == first
                    && ReferenceEquals(runs.Get(text, style, 0).Surface, runs.Get(text, style, 0).Surface)
                    && painter.Measure(string.Empty, style) <= 0
                    && Math.Abs(painter.Measure(text, style) - first) < 1
                    && painter.LineHeight(style) == runs.LineHeight(style)
                    && TextRuns.LineHeightOf(null, Size) == 0 && painter.Faces.Get(TextFamily.Sans, false, false) is not null;
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies text of any size gives a run a surface can hold, or none, as text of no size does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextSize_GivesARunOrNone()
    {
        var checkedCases = 0;
        var size = Gen.OneOf(Gen.Int[-MostCharacters, 0], Gen.Int[1, Size], Gen.Int[HugeSize, HugeSize + HugeSize]);
        Gen.Select(Texts, size).Sample(
            (text, points) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                backend.Resize(new(FrameSide, FrameSide));
                using var runs = new TextRuns(backend.Surfaces);
                var run = runs.Get(text, new(points, TextWeight.Normal), 0);

                // A run of no size has nothing to draw. One of huge text is left out unless it is narrow enough for a surface, as marks are.
                return points <= 0 ? run.Surface is null : run.Surface is null || run.Surface.ByteSize <= Array.MaxLength;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a family and style past those bundled, either side, gives no face, and one bundled gives a face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFamilyAndStyle_GivesABundledFaceOrNone()
    {
        var checkedCases = 0;
        var faces = new BundledFaces();
        var family = Gen.OneOf(Gen.Int[0, (int)TextFamily.Mono], Gen.Int[int.MinValue, -1], Gen.Int[MostCharacters, int.MaxValue]);
        Gen.Select(family, Gen.Bool, Gen.Bool).Sample(
            (number, bold, italic) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bundled = number is >= 0 and <= (int)TextFamily.Mono;
                return (faces.Get((TextFamily)number, bold, italic) is not null) == bundled;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Puts good, damaged, huge, unreadable and dangling font files in a folder.</summary>
    /// <param name="folder">The folder.</param>
    private static void Fill(string folder)
    {
        File.WriteAllBytes(Path.Combine(folder, "plain.ttf"), SfntBuilder.Build(TestFonts.CharacterTables(Codes[..(Codes.Length / (1 + 1))])));
        File.WriteAllBytes(Path.Combine(folder, "NotoSansSymbols.ttf"), SfntBuilder.Build(TestFonts.CharacterTables(Codes[(Codes.Length / (1 + 1))..^1])));
        File.WriteAllBytes(Path.Combine(folder, "junk.otf"), [1, 1, 1, 1]);
        using (var huge = File.Create(Path.Combine(folder, "huge.ttf")))
        {
            huge.SetLength(LargestFile + 1);
        }

        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var unreadable = Path.Combine(folder, "unreadable.ttf");
        File.WriteAllBytes(unreadable, [1]);
        File.SetUnixFileMode(unreadable, UnixFileMode.None);
        _ = File.CreateSymbolicLink(Path.Combine(folder, "dangling.ttf"), Path.Combine(folder, "nothing-here"));
    }

    /// <summary>Reads a bundled range and its family, or is refused one that does not exist.</summary>
    /// <param name="faces">The faces.</param>
    /// <param name="index">The range.</param>
    /// <returns><see langword="true"/> when it answered as documented.</returns>
    private static bool Range(BundledScriptFonts faces, int index)
    {
        try
        {
            var family = BundledScriptFonts.FamilyOf(index);
            var face = faces.Read(index);
            return family.Length > 0 && ReferenceEquals(face, faces.Read(index));
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
