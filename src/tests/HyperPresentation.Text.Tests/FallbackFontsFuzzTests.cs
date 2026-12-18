// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the fallback font finder folders of any names and any characters, with folders that hold no fonts, and checks what it answers.</summary>
public sealed class FallbackFontsFuzzTests
{
    /// <summary>The generator of the places of a user.</summary>
    private static readonly Gen<FontPlaces> Places = Gen.Select(FuzzNumbers.Word, FuzzNumbers.Word, FuzzNumbers.Word, static (home, system, local) => new FontPlaces(home, system, local));

    /// <summary>Verifies that any places give folders that are fully qualified and listed once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPlaces_GiveFullyQualifiedFoldersOnce()
    {
        var cases = new CaseCount();
        Places.Sample(
            places =>
            {
                _ = cases.Add();
                var folders = FallbackFonts.FontFolders(places);
                return Array.TrueForAll(folders, Path.IsPathFullyQualified) && folders.Distinct(StringComparer.Ordinal).Count() == folders.Length;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a finder that searches no folders answers with no face or with a face that has the character, and answers the same way each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCharacter_FindsAFaceThatHasItOrNothing_TheSameEachTime()
    {
        var cases = new CaseCount();
        var finder = new FallbackFonts([]);
        EnumValues.CodePoints.Where(EnumValues.IsScalar).Sample(
            codePoint =>
            {
                _ = cases.Add();
                var rune = new Rune(codePoint);
                var first = finder.Find(rune);
                var second = finder.Find(rune);
                return first is null ? second is null : first.Has(rune) && second is not null && second.Has(rune);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a missing list of folders is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_MissingFolders_IsRefused() =>
        await Assert.That(static () => new FallbackFonts(null!)).Throws<ArgumentNullException>();
}
