// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks a font file's faces are matched to a character from their directory and 'cmap' table alone.</summary>
public sealed class SfntFileCmapTests
{
    /// <summary>A character the test fonts have.</summary>
    private const int Wanted = 0xF0000;

    /// <summary>A character only the second face of the collection has.</summary>
    private const int SecondOnly = 0xF0400;

    /// <summary>A character no test font has.</summary>
    private const int Nowhere = 0xF0500;

    /// <summary>The most faces the fallback search looks at.</summary>
    private const int Faces = 4;

    /// <summary>The 'cmap' table tag.</summary>
    private const string CmapTag = "cmap";

    /// <summary>Verifies a single font is matched when its 'cmap' maps the character, and not otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FaceWith_SingleFont_IsTheFirstFaceWhenMapped()
    {
        var font = TestFonts.WithCharacter(Wanted);

        await Assert.That(FaceIn(font, Wanted, Faces)).IsEqualTo(0);
        await Assert.That(FaceIn(font, Nowhere, Faces)).IsEqualTo(-1);
    }

    /// <summary>Verifies the face of a collection that maps the character is found, but only among the faces looked at.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FaceWith_Collection_FindsTheFaceThatMapsIt()
    {
        var collection = SfntBuilder.Collection(TestFonts.CharacterTables(Wanted), TestFonts.CharacterTables(SecondOnly));

        await Assert.That(FaceIn(collection, Wanted, Faces)).IsEqualTo(0);
        await Assert.That(FaceIn(collection, SecondOnly, Faces)).IsEqualTo(1);
        await Assert.That(FaceIn(collection, SecondOnly, 1)).IsEqualTo(-1);
        await Assert.That(FaceIn(collection, Nowhere, Faces)).IsEqualTo(-1);
    }

    /// <summary>Verifies files that are not fonts, have no 'cmap', a damaged one or one cut short are not matched.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FaceWith_UnusableFiles_AreNotMatched()
    {
        var withoutCmap = SfntBuilder.Build([.. TestFonts.CharacterTables(Wanted).Where(static table => table.Tag != CmapTag)]);
        var damaged = SfntBuilder.Build([.. TestFonts.CharacterTables(Wanted).Select(static table => table.Tag == CmapTag ? SfntTable.From(CmapTag, "0 1 3 10 i:4096") : table)]);
        var font = TestFonts.WithCharacter(Wanted);

        await Assert.That(FaceIn("not a font at all"u8.ToArray(), Wanted, Faces)).IsEqualTo(-1);
        await Assert.That(FaceIn([], Wanted, Faces)).IsEqualTo(-1);
        await Assert.That(FaceIn(withoutCmap, Wanted, Faces)).IsEqualTo(-1);
        await Assert.That(FaceIn(damaged, Wanted, Faces)).IsEqualTo(-1);
        await Assert.That(FaceIn(font[..(font.Length >> 1)], Wanted, Faces)).IsEqualTo(-1);
    }

    /// <summary>Verifies a read stops at the end of the file and gives what it read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_StopsAtTheEndOfTheFile()
    {
        var bytes = TestFonts.WithCharacter(Wanted);
        var path = Write(bytes);
        try
        {
            using var file = File.OpenHandle(path);
            var buffer = new byte[bytes.Length + Faces];

            await Assert.That(SfntFileCmap.Read(file, buffer, 0)).IsEqualTo(bytes.Length);
            await Assert.That(SfntFileCmap.Read(file, buffer, bytes.Length)).IsEqualTo(0);
            await Assert.That(buffer.AsSpan(0, bytes.Length).SequenceEqual(bytes)).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Writes font bytes to a file and finds the face that has a character.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="codePoint">The character.</param>
    /// <param name="faces">The most faces to look at.</param>
    /// <returns>The face, or -1.</returns>
    private static int FaceIn(byte[] bytes, int codePoint, int faces)
    {
        var path = Write(bytes);
        try
        {
            using var file = File.OpenHandle(path);
            return SfntFileCmap.FaceWith(file, new(codePoint), faces);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Writes bytes to a new temporary file.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The file's path.</returns>
    private static string Write(byte[] bytes)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.ttf");
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
