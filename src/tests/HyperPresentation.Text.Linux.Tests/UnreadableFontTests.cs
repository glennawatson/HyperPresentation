// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Tests;

namespace HyperPresentation.Text.Linux.Tests;

/// <summary>Checks font files that are listed like fonts but cannot be read.</summary>
public sealed class UnreadableFontTests
{
    /// <summary>A private use character, which only the test's fonts hold.</summary>
    private const int Wanted = 0xF0000;

    /// <summary>The most characters looked for past the wanted one.</summary>
    private const int Span = 0x400;

    /// <summary>Verifies a locked file and a link to nothing are passed over, and the readable font is still found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Find_UnreadableFiles_ArePassedOver()
    {
        var folder = Directory.CreateTempSubdirectory("hpfonts");
        try
        {
            var locked = Path.Combine(folder.FullName, "NotoSansCJK-Locked.ttf");
            await File.WriteAllBytesAsync(locked, TestFonts.WithCharacter(Wanted));
            File.SetUnixFileMode(locked, UnixFileMode.None);
            _ = File.CreateSymbolicLink(Path.Combine(folder.FullName, "NotoSansCJK-Gone.ttf"), Path.Combine(folder.FullName, "nothing-here"));
            await File.WriteAllBytesAsync(Path.Combine(folder.FullName, "NotoSansCJK-Wanted.ttf"), SfntBuilder.Build(TestFonts.CharacterTables(Wanted)));
            var fallback = new FallbackFonts([folder.FullName]);

            await Assert.That(fallback.Find(new(Wanted))).IsNotNull();
            Gen.Int[Wanted + 1, Wanted + Span].Sample(code => fallback.Find(new(code)) is null, iter: FuzzCounts.CostlyIterations, threads: 1);
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
