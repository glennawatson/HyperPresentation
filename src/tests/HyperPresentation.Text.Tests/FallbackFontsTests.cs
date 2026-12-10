// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using TUnit.Core.Enums;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that fonts are found for characters the bundled face lacks: in the user's font folders, then in the bundled script fonts.</summary>
[NotInParallel]
public sealed class FallbackFontsTests
{
    /// <summary>The environment variable the user's home folder comes from.</summary>
    private const string Home = "HOME";

    /// <summary>The first character of the range the wanted font has, in a private use plane.</summary>
    private const int WantedFirst = 0xF0000;

    /// <summary>The last character of the range the wanted font has.</summary>
    private const int WantedLast = 0xF0300;

    /// <summary>A character only the second face of the font collection has.</summary>
    private const int CollectionOnly = 0xF0400;

    /// <summary>A character no font has.</summary>
    private const int Nowhere = 0xF0500;

    /// <summary>The first of the many characters no font has, used to fill the memory of missing characters.</summary>
    private const int ManyFirst = 0x100000;

    /// <summary>More missing characters than the memory of them holds.</summary>
    private const int ManyCount = 4200;

    /// <summary>A Devanagari letter, which a bundled script font has.</summary>
    private const int Devanagari = 0x0915;

    /// <summary>The size of a font file past the largest one read.</summary>
    private const long TooLarge = (64L << 20) + 1;

    /// <summary>The name part that makes a file the first one read.</summary>
    private const string First = "NotoSansCJK";

    /// <summary>The name of a font file.</summary>
    private const string Extension = ".ttf";

    /// <summary>Verifies that the font folders are searched, damaged and oversized files are skipped, and a missing character is remembered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [ExcludeOn(OS.Windows)]
    public async Task Find_SearchesTheUsersFontFolders()
    {
        var home = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var saved = Environment.GetEnvironmentVariable(Home);
        try
        {
            WriteFonts(home);
            Environment.SetEnvironmentVariable(Home, home);
            var fallback = new FallbackFonts();

            await Assert.That(fallback.Find(new(Nowhere))).IsNull();
            await Assert.That(fallback.Find(new(Nowhere))).IsNull();
            var wanted = fallback.Find(new(WantedFirst));
            var collected = fallback.Find(new(CollectionOnly));

            await Assert.That(wanted).IsNotNull();
            await Assert.That(fallback.Find(new(WantedFirst))).IsSameReferenceAs(wanted);
            await Assert.That(fallback.Find(new(WantedLast))).IsSameReferenceAs(wanted);
            await Assert.That(collected).IsNotNull();
            await Assert.That(collected).IsNotSameReferenceAs(wanted);
            await Assert.That(fallback.Find(new(Devanagari))).IsNotNull();
        }
        finally
        {
            Environment.SetEnvironmentVariable(Home, saved);
            Directory.Delete(home, true);
        }
    }

    /// <summary>Verifies that the memory of missing characters is cleared when it is full, so a character is looked for again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_ManyMissingCharacters_ClearsTheMemory()
    {
        var fallback = new FallbackFonts();

        for (var i = 0; i < ManyCount; i++)
        {
            _ = fallback.Find(new(ManyFirst + i));
        }

        await Assert.That(fallback.Find(new(ManyFirst))).IsNull();
    }

    /// <summary>Verifies the font folders searched on Windows, macOS and the other systems, the user's own among them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FontFolders_FollowTheSystem()
    {
        const string fonts = "Fonts";
        var places = new FontPlaces(Path.Combine("u", "me"), Path.Combine("w", fonts), Path.Combine("u", "local"));

        using (Assert.Multiple())
        {
            await Assert.That(FallbackFonts.FontFolders(true, false, places))
                .IsEquivalentTo([places.SystemFonts, Path.Combine(places.LocalData, "Microsoft", "Windows", fonts)]);
            await Assert.That(FallbackFonts.FontFolders(false, true, places)).Contains(Path.Combine(places.Home, "Library", "Fonts"));
            await Assert.That(FallbackFonts.FontFolders(false, false, places)).Contains(Path.Combine(places.Home, ".fonts"));
        }
    }

    /// <summary>Writes the font files the search reads.</summary>
    /// <param name="home">The folder standing in for the user's home folder.</param>
    private static void WriteFonts(string home)
    {
        var fonts = OperatingSystem.IsMacOS() ? Path.Combine(home, "Library", "Fonts") : Path.Combine(home, ".fonts");
        _ = Directory.CreateDirectory(fonts);
        File.WriteAllText(Path.Combine(fonts, "readme.txt"), "not a font");
        File.WriteAllBytes(Path.Combine(fonts, $"{First}-Broken{Extension}"), "not a font at all"u8);
        File.WriteAllBytes(Path.Combine(fonts, $"{First}-Without{Extension}"), TestFonts.WithCharacter('a'));
        using (var huge = new FileStream(Path.Combine(fonts, $"{First}-Huge{Extension}"), FileMode.Create))
        {
            huge.SetLength(TooLarge);
        }

        var locked = Path.Combine(fonts, $"{First}-Locked{Extension}");
        File.WriteAllBytes(locked, TestFonts.WithCharacter('b'));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(locked, UnixFileMode.None);

            // A link to a file that is gone is listed like a font but cannot be read.
            _ = File.CreateSymbolicLink(Path.Combine(fonts, $"{First}-Gone{Extension}"), Path.Combine(home, "gone"));
        }

        var wanted = SfntBuilder.Build(TestFonts.CharacterTables(WantedFirst, WantedLast));
        File.WriteAllBytes(Path.Combine(fonts, $"{First}-Wanted{Extension}"), wanted);
        var collection = SfntBuilder.Collection(TestFonts.CharacterTables('c', 'c'), TestFonts.CharacterTables(CollectionOnly, CollectionOnly));
        File.WriteAllBytes(Path.Combine(fonts, $"{First}-Collection.ttc"), collection);
    }
}
