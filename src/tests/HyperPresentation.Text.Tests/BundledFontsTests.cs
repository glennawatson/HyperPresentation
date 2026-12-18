// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the bundled Latin faces and the bundled script faces: which one has a character, and how they are opened.</summary>
public sealed class BundledFontsTests
{
    /// <summary>A family number no family has.</summary>
    private const int NoFamily = 9;

    /// <summary>The first Armenian code point, which no font has a glyph for.</summary>
    private const int Unassigned = 0x0530;

    /// <summary>The code point of Armenian capital Ayb.</summary>
    private const int Ayb = 0x0531;

    /// <summary>A Devanagari letter and a Thai letter, which no one bundled font covers together.</summary>
    private const string TwoScripts = "कก";

    /// <summary>The name of a font file that is not bundled.</summary>
    private const string MissingFile = "HyperPresentation.Text.Faces.Missing.ttf.z";

    /// <summary>Verifies the script a code point belongs to, and that code points between or outside the ranges belong to none.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="family">The family of the script's font, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x41, "")]
    [Arguments(0x052F, "")]
    [Arguments(0x0530, "Noto Sans Armenian")]
    [Arguments(0x058F, "Noto Sans Armenian")]
    [Arguments(0x0590, "")]
    [Arguments(0x0915, "Noto Sans Devanagari")]
    [Arguments(0x0E01, "Noto Sans Thai")]
    [Arguments(0x1780, "Noto Sans Khmer")]
    [Arguments(0xA8E0, "Noto Sans Devanagari")]
    [Arguments(0xA900, "")]
    [Arguments(0x10FFFF, "")]
    public async Task IndexOf_FindsTheScript(int codePoint, string family)
    {
        var index = BundledScriptFonts.IndexOf(codePoint);

        await Assert.That(index < 0 ? string.Empty : BundledScriptFonts.FamilyOf(index)).IsEqualTo(family);
    }

    /// <summary>Verifies that a font opens for a character it has, and not for one it lacks or one of another script.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_ReturnsTheFaceOnlyForCharactersItHas()
    {
        var fonts = new BundledScriptFonts();

        await Assert.That(fonts.Open(Ayb)).IsNotNull();
        await Assert.That(fonts.Open(Ayb)).IsSameReferenceAs(fonts.Open(Ayb));
        await Assert.That(fonts.Open(Unassigned)).IsNull();
        await Assert.That(fonts.Open('a')).IsNull();
    }

    /// <summary>Verifies that a script's font is read from the assembly once, and a later read gets the font kept the first time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_KeepsTheFontReadFirst()
    {
        var fonts = new BundledScriptFonts();
        var index = BundledScriptFonts.IndexOf(Ayb);

        var first = fonts.Read(index);

        await Assert.That(first).IsNotNull();
        await Assert.That(fonts.Read(index)).IsSameReferenceAs(first);
    }

    /// <summary>Verifies the font that has every character of a text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenFor_NeedsOneFontForTheWholeText()
    {
        var fonts = new BundledScriptFonts();

        await Assert.That(fonts.OpenFor("क ख")).IsNotNull();
        await Assert.That(fonts.OpenFor("plain text")).IsNull();
        await Assert.That(fonts.OpenFor(TwoScripts)).IsNull();
        await Assert.That(() => fonts.OpenFor(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a family that does not exist gives no face, and that a missing resource gives no data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BundledFaces_UnknownFamilyOrResource_IsNull()
    {
        await Assert.That(new BundledFaces().Get((TextFamily)NoFamily, false, false)).IsNull();
        await Assert.That(BundledFaces.Unpack(MissingFile)).IsNull();
        await Assert.That(BundledFaces.OpenResource(MissingFile)).IsNull();
        await Assert.That(BundledFaces.OpenResource("HyperPresentation.Text.Faces.Arimo-Regular.ttf.z")).IsNotNull();
        await Assert.That(BundledScriptFonts.OpenPacked(null)).IsNull();
    }

    /// <summary>
    /// Verifies that a family number that wraps round to the slot of a real face when it is multiplied by the styles has no face; the
    /// fuzz tests found that the most negative number gave the regular sans face.
    /// </summary>
    /// <param name="family">The family number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue)]
    [Arguments(0x40000000)]
    [Arguments(-1)]
    public async Task Get_FamilyNumberThatWrapsRound_IsNull(int family) =>
        await Assert.That(new BundledFaces().Get((TextFamily)family, false, false)).IsNull();

    /// <summary>Verifies that every bundled font file name is found and unpacks to a font, and that a name that is not bundled is not found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_EveryBundledName_IsFound_AndAnUnknownNameIsNot()
    {
        foreach (var name in BundledFontFiles.Names)
        {
            await Assert.That(BundledFontFiles.Find(name).IsEmpty).IsFalse().Because(name);
            await Assert.That(BundledFaces.Unpack(name)).IsNotNull().Because(name);
        }

        await Assert.That(BundledFontFiles.Find(MissingFile).IsEmpty).IsTrue();
        await Assert.That(BundledFontFiles.Find(string.Empty).IsEmpty).IsTrue();
    }
}
