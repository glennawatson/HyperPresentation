// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the text weights every defined value, and checks a strong weight picks a face other than the normal weight's.</summary>
public sealed class TextWeightFuzzTests
{
    /// <summary>The most text weights.</summary>
    private const int WeightCount = 2;

    /// <summary>Verifies every weight is numbered from zero, names itself, and a style of that weight draws with a bundled face.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWeight_IsNumberedNamedAndHasABundledFace()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        Gen.Select(Gen.Enum<TextWeight>(), Gen.Enum<TextFamily>()).Sample(
            (weight, family) =>
            {
                _ = cases.Add();
                var strong = weight == TextWeight.Strong;
                return (int)weight is >= 0 and < WeightCount
                    && Enum.IsDefined(weight)
                    && Enum.Parse<TextWeight>(weight.ToString()) == weight
                    && faces.Get(family, strong, false) is { } face
                    && ReferenceEquals(face, faces.Get(family, strong, false))
                    && (!strong || !ReferenceEquals(face, faces.Get(family, false, false)));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
