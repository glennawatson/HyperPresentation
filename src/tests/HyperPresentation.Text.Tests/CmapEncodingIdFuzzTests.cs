// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives cmap encoding identifiers any platform and encoding.</summary>
public sealed class CmapEncodingIdFuzzTests
{
    /// <summary>Verifies an identifier keeps its platform and encoding and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPair_IsKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (platform, encoding) =>
            {
                _ = cases.Add();
                var id = new CmapEncodingId(platform, encoding);
                var copy = new CmapEncodingId(platform, encoding);
                var (deconstructedPlatform, deconstructedEncoding) = id;
                return id.Platform == platform && id.Encoding == encoding
                    && deconstructedPlatform == platform && deconstructedEncoding == encoding
                    && id == copy && id.GetHashCode() == copy.GetHashCode()
                    && id != id with { Platform = platform + 1 } && id != id with { Encoding = encoding + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of identifiers follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIdentifiers_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, static (platform, encoding) => new CmapEncodingId(platform, encoding)).Equality();

        await Assert.That(new CmapEncodingId(0, 0)).IsEqualTo(default(CmapEncodingId));
    }
}
