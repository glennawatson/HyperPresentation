// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the text families every defined value and numbers no family has.</summary>
public sealed class TextFamilyFuzzTests
{
    /// <summary>The most text families.</summary>
    private const int FamilyCount = 3;

    /// <summary>Verifies every family is numbered from zero in order, names itself, and has a bundled face of every weight and slant.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFamily_IsNumberedNamedAndHasBundledFaces()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(Gen.Enum<TextFamily>(), Gen.Bool, Gen.Bool).Sample(
            (family, bold, italic) =>
            {
                _ = cases.Add();
                return (int)family is >= 0 and < FamilyCount
                    && Enum.IsDefined(family)
                    && Enum.Parse<TextFamily>(family.ToString()) == family
                    && faces.Get(family, bold, italic) is not null;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a number no family has is not defined and has no bundled face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUndefinedNumber_HasNoBundledFace()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(FuzzNumbers.Number.Where(static number => number is < 0 or >= FamilyCount), Gen.Bool, Gen.Bool).Sample(
            (number, bold, italic) =>
            {
                _ = cases.Add();
                var family = (TextFamily)number;
                return !Enum.IsDefined(family) && faces.Get(family, bold, italic) is null;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
