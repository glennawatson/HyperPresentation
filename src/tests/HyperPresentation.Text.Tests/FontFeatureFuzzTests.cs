// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives font features any name and value.</summary>
public sealed class FontFeatureFuzzTests
{
    /// <summary>Verifies a feature keeps its name and value and is compared by both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNameAndValue_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, FuzzNumbers.Number).Sample(
            (label, value) =>
            {
                _ = cases.Add();
                var feature = new FontFeature(label, value);
                var copy = new FontFeature(new(label.AsSpan()), value);
                var (deconstructedLabel, deconstructedValue) = feature;
                return feature.Tag.AsSpan().SequenceEqual(label) && feature.Value == value
                    && deconstructedLabel.AsSpan().SequenceEqual(label) && deconstructedValue == value
                    && feature == copy && feature.GetHashCode() == copy.GetHashCode()
                    && feature != feature with { Tag = $"{label}x" } && feature != feature with { Value = value + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies turning a feature on gives the value one and off gives zero, for any name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_CanBeSwitchedOnOrOff()
    {
        var cases = new CaseCount();
        FuzzNumbers.Word.Sample(
            label =>
            {
                _ = cases.Add();
                return FontFeature.On(label) == new FontFeature(label, 1) && FontFeature.Off(label) == new FontFeature(label, 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
