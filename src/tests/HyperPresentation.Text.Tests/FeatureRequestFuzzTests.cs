// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives feature requests any tag, mask and value.</summary>
public sealed class FeatureRequestFuzzTests
{
    /// <summary>Verifies a request keeps its tag, mask and value and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Mask, FuzzNumbers.Mask, FuzzNumbers.Number).Sample(
            (tag, mask, value) =>
            {
                _ = cases.Add();
                var request = new FeatureRequest(tag, mask, value);
                var copy = new FeatureRequest(tag, mask, value);
                var (deconstructedTag, deconstructedMask, deconstructedValue) = request;
                return request.Tag == tag && request.Mask == mask && request.Value == value
                    && deconstructedTag == tag && deconstructedMask == mask && deconstructedValue == value
                    && request == copy && request.GetHashCode() == copy.GetHashCode()
                    && request != request with { Tag = tag + 1 } && request != request with { Mask = mask + 1 } && request != request with { Value = value + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a request made for every glyph asks for the tag in the global mask with the value one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTag_CanBeRequestedEverywhere()
    {
        var cases = new CaseCount();
        FuzzNumbers.Mask.Sample(
            tag =>
            {
                _ = cases.Add();
                var request = FeatureRequest.Everywhere(tag);
                return request.Tag == tag && request.Mask == ShapeMasks.Global && request.Value == 1 && request == new FeatureRequest(tag, ShapeMasks.Global, 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
