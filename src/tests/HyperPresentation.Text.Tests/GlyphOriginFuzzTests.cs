// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives glyph origins any coordinates.</summary>
public sealed class GlyphOriginFuzzTests
{
    /// <summary>The largest coordinate.</summary>
    private const int Largest = 5_000;

    /// <summary>Gets coordinates.</summary>
    private static Gen<float> Coordinate { get; } = Gen.Int[-Largest, Largest].Select(static value => (float)value);

    /// <summary>Verifies an origin keeps its coordinates and is equal to, and hashes like, an origin of the same coordinates.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCoordinates_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(Coordinate, Coordinate).Sample(
            (x, y) =>
            {
                _ = cases.Add();
                var origin = new GlyphOrigin(x, y);
                var copy = new GlyphOrigin(x, y);
                var (deconstructedX, deconstructedY) = origin;
                return FuzzFloats.Near(origin.X, x) && FuzzFloats.Near(origin.Y, y)
                    && FuzzFloats.Near(deconstructedX, x) && FuzzFloats.Near(deconstructedY, y)
                    && origin == copy && origin.GetHashCode() == copy.GetHashCode()
                    && origin != origin with { X = x + 1 } && origin != origin with { Y = y + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of origins follows the rules of equality for any two origins, and for equal ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrigins_FollowTheRulesOfEquality()
    {
        Gen.Select(Coordinate, Coordinate, static (x, y) => new GlyphOrigin(x, y)).Equality();

        await Assert.That(new GlyphOrigin(0, 0)).IsEqualTo(default(GlyphOrigin));
    }
}
