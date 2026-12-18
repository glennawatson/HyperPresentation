// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Text.Tests;

/// <summary>Reads font files of any bytes from disk and asks which face has a character, and checks the answers against the bytes written.</summary>
public sealed class SfntFileCmapFuzzTests
{
    /// <summary>The most bytes of a file read.</summary>
    private const int MostBytes = 200;

    /// <summary>The most faces asked about.</summary>
    private const int MostFaces = 4;

    /// <summary>Verifies reading gives the bytes of the file from the offset, as many as the buffer holds or the file has left, and none from past the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRead_GivesTheBytesTheFileHasFromTheOffset()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], Gen.Int[0, MostBytes + MostFaces], Gen.Int[0, MostBytes + MostFaces]).Sample(
            (bytes, offset, length) =>
            {
                _ = cases.Add();
                return WithFile(
                    bytes,
                    file =>
                    {
                        var buffer = new byte[length];
                        var read = SfntFileCmap.Read(file, buffer, offset);
                        var expected = bytes.AsSpan(Math.Min(offset, bytes.Length), Math.Min(length, Math.Max(0, bytes.Length - offset)));
                        return read == expected.Length && buffer.AsSpan(0, read).SequenceEqual(expected);
                    });
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await cases.AssertRanAsync(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies the face of a font file that has a character is found, no face is found for any other character, and none is looked at when no faces are asked about.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AFontFile_HasTheFaceThatMapsTheCharacter()
    {
        var cases = new CaseCount();
        var letter = Gen.Char['a', 'z'].Select(static value => (int)value);
        Gen.Select(letter, letter, Gen.Int[-1, MostFaces]).Sample(
            (mapped, asked, faces) =>
            {
                _ = cases.Add();
                return WithFile(
                    TestFonts.WithCharacter(mapped),
                    file => SfntFileCmap.FaceWith(file, new(asked), faces) == (mapped == asked && faces > 0 ? 0 : -1));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await cases.AssertRanAsync(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a damaged font file gives a face number inside the faces asked about, or none, and never fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ADamagedFontFile_GivesAFaceInRangeOrNone()
    {
        var cases = new CaseCount();
        Gen.Select(DamagedBytes.Of(Gen.Char['a', 'z'].Select(static value => TestFonts.WithCharacter(value))), EnumValues.CodePoints.Where(EnumValues.IsScalar), Gen.Int[-1, MostFaces]).Sample(
            (bytes, codePoint, faces) =>
            {
                _ = cases.Add();
                return WithFile(bytes, file => SfntFileCmap.FaceWith(file, new(codePoint), faces) is var face && face >= -1 && face < Math.Max(faces, 1));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await cases.AssertRanAsync(FuzzCounts.CostlyIterations);
    }

    /// <summary>Writes bytes to a file of their own, runs a check on it, and deletes the file.</summary>
    /// <param name="bytes">The bytes of the file.</param>
    /// <param name="check">The check, given a handle to read the file with.</param>
    /// <returns>What the check gave.</returns>
    private static bool WithFile(byte[] bytes, Func<SafeFileHandle, bool> check)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.font");
        File.WriteAllBytes(path, bytes);
        try
        {
            using var file = File.OpenHandle(path);
            return check(file);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
