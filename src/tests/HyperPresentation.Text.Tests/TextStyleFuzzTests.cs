// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives text styles any size, weight and family.</summary>
public sealed class TextStyleFuzzTests
{
    /// <summary>Gets styles of every size, weight and family.</summary>
    public static Gen<TextStyle> Styles { get; } = Gen.Select(
        FuzzNumbers.Number,
        Gen.Enum<TextWeight>(),
        Gen.Enum<TextFamily>(),
        static (size, weight, family) => new TextStyle(size, weight) { Family = family });

    /// <summary>Verifies a style keeps its size, weight and family and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStyle_IsKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, Gen.Enum<TextWeight>(), Gen.Enum<TextFamily>()).Sample(
            (size, weight, family) =>
            {
                _ = cases.Add();
                var style = new TextStyle(size, weight) { Family = family };
                var copy = new TextStyle(size, weight) { Family = family };
                var (deconstructedSize, deconstructedWeight) = style;
                return style.Size == size && style.Weight == weight && style.Family == family
                    && deconstructedSize == size && deconstructedWeight == weight
                    && style == copy && style.GetHashCode() == copy.GetHashCode()
                    && style != style with { Size = size + 1 }
                    && style != style with { Weight = weight == TextWeight.Normal ? TextWeight.Strong : TextWeight.Normal }
                    && style != style with { Family = family == TextFamily.Sans ? TextFamily.Mono : TextFamily.Sans };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of styles follows the rules of equality, and a style made with no family is the sans family.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStyles_FollowTheRulesOfEquality()
    {
        Styles.Equality();

        await Assert.That(new TextStyle(0, TextWeight.Normal).Family).IsEqualTo(TextFamily.Sans);
    }
}
