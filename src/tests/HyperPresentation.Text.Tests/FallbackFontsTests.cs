// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that fonts are found for characters the bundled face lacks: in the user's font folders, then in the bundled script fonts.</summary>
public sealed class FallbackFontsTests
{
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

    /// <summary>A character that both fonts of one block have.</summary>
    private const int SharedBlockFirst = 0xF1000;

    /// <summary>A character of the same block that only the second font has.</summary>
    private const int SharedBlockSecond = 0xF1001;

    /// <summary>A Devanagari letter, which a bundled script font has.</summary>
    private const int Devanagari = 0x0915;

    /// <summary>The folder under the test home that holds the font files.</summary>
    private const string FontsFolder = "fonts";

    /// <summary>The most font files one search reads.</summary>
    private const int FilesPerSearch = 48;

    /// <summary>The size of a font file past the largest one read.</summary>
    private const long TooLarge = (64L << 20) + 1;

    /// <summary>The name part that makes a file the first one read.</summary>
    private const string First = "NotoSansCJK";

    /// <summary>The name of a font file.</summary>
    private const string Extension = ".ttf";

    /// <summary>
    /// Verifies that the font folders are searched, a folder that does not exist and damaged and oversized files are skipped, a
    /// missing character is remembered, and a character no folder has comes from the bundled script fonts.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_SearchesTheFontFolders()
    {
        var home = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var fonts = WriteFonts(home);
            var fallback = new FallbackFonts([Path.Combine(home, "missing"), fonts]);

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
            Directory.Delete(home, true);
        }
    }

    /// <summary>
    /// Verifies a character keeps the font it was first found in after another character of its block is found in a different font,
    /// so text measures the same each time.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_KeepsACharactersFontWhenItsBlockGrows()
    {
        var home = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var fonts = Directory.CreateDirectory(Path.Combine(home, FontsFolder)).FullName;
            await File.WriteAllBytesAsync(Path.Combine(fonts, $"{First}-Partial{Extension}"), TestFonts.WithCharacter(SharedBlockFirst));
            await File.WriteAllBytesAsync(Path.Combine(fonts, $"Noto-Full{Extension}"), SfntBuilder.Build(TestFonts.CharacterTables(SharedBlockFirst, SharedBlockSecond)));
            var fallback = new FallbackFonts([fonts]);

            var first = fallback.Find(new(SharedBlockFirst));
            var second = fallback.Find(new(SharedBlockSecond));

            await Assert.That(second).IsNotNull();
            await Assert.That(second).IsNotSameReferenceAs(first);
            await Assert.That(fallback.Find(new(SharedBlockFirst))).IsSameReferenceAs(first);
            await Assert.That(fallback.Find(new(SharedBlockSecond))).IsSameReferenceAs(second);
        }
        finally
        {
            Directory.Delete(home, true);
        }
    }

    /// <summary>
    /// Verifies a character no font was found for stays without one after a font that has it is kept for another character of its
    /// block, so text measures the same each time. The general search runs out of files before it reaches that font, which a later
    /// search by script name finds.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_KeepsACharacterMissingWhenItsBlockLaterFindsAFont()
    {
        var home = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var fonts = Directory.CreateDirectory(Path.Combine(home, FontsFolder)).FullName;
            var without = TestFonts.WithCharacter('a');
            for (var i = 0; i < FilesPerSearch; i++)
            {
                await File.WriteAllBytesAsync(Path.Combine(fonts, $"{First}-Without{i}{Extension}"), without);
            }

            var keeper = SfntBuilder.Build(TestFonts.CharacterTables(SharedBlockFirst, SharedBlockSecond, Devanagari));
            await File.WriteAllBytesAsync(Path.Combine(fonts, $"Mangal{Extension}"), keeper);
            var fallback = new FallbackFonts([fonts]);

            var before = fallback.Find(new(SharedBlockFirst));
            var named = fallback.Find(new(Devanagari));
            var neighbour = fallback.Find(new(SharedBlockSecond));

            await Assert.That(before).IsNull();
            await Assert.That(named).IsNotNull();
            await Assert.That(neighbour).IsSameReferenceAs(named);
            await Assert.That(fallback.Find(new(SharedBlockFirst))).IsNull();
        }
        finally
        {
            Directory.Delete(home, true);
        }
    }

    /// <summary>Verifies that the memory of missing characters is cleared when it is full, so a character is looked for again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_ManyMissingCharacters_ClearsTheMemory()
    {
        var fallback = new FallbackFonts([]);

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
    /// <param name="home">The folder to write them under.</param>
    /// <returns>The folder the fonts are in.</returns>
    private static string WriteFonts(string home)
    {
        var fonts = Path.Combine(home, FontsFolder);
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
        return fonts;
    }
}
