// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the bundled faces every family and style, family numbers that are not families, and names that are not resources.</summary>
public sealed class BundledFacesFuzzTests
{
    /// <summary>The number of families.</summary>
    private const int FamilyCount = 3;

    /// <summary>Verifies every family and style has a face that draws a letter, and is the same face each time it is asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFamilyAndStyle_HasTheSameFaceEachTime()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(Gen.Enum<TextFamily>(), Gen.Bool, Gen.Bool).Sample(
            (family, bold, italic) =>
            {
                _ = cases.Add();
                var face = faces.Get(family, bold, italic);
                return face is not null && ReferenceEquals(face, faces.Get(family, bold, italic)) && face.GlyphOfCodePoint('A') > 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a number that is not one of the families has no face, whatever its style, the most negative number included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberThatIsNotAFamily_HasNoFace()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(FuzzNumbers.Number, Gen.Bool, Gen.Bool).Sample(
            (number, bold, italic) =>
            {
                _ = cases.Add();
                return (faces.Get((TextFamily)number, bold, italic) is null) == ((uint)number >= FamilyCount);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every resource name opens a face, and any other text opens none and unpacks to nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_OpensAFaceOnlyIfItIsABundledResource()
    {
        var cases = new CaseCount();
        var names = BundledFontFiles.Names;
        Gen.Select(Gen.Int[0, names.Length - 1], FuzzNumbers.Word).Sample(
            (pick, word) =>
            {
                _ = cases.Add();
                var bundled = Array.IndexOf(names, word) >= 0;
                return BundledFaces.Unpack(names[pick]) is not null && BundledFaces.OpenResource(names[pick])?.Program.GlyphCount > 0
                    && (bundled || (BundledFaces.Unpack(word) is null && BundledFaces.OpenResource(word) is null));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
