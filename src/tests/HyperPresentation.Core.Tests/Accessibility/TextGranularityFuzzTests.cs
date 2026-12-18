// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the text granularities have distinct names and numbers, and that every one finds a span in any text.</summary>
public sealed class TextGranularityFuzzTests
{
    /// <summary>Fuzzes the granularities: every granularity has its own name and number, and a name or a number is read back as the granularity it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyGranularity_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<TextGranularity>();

    /// <summary>Fuzzes the use of each granularity: at any place of any text it gives a span inside the text, in order, and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyGranularity_FindsASpanInsideAnyText() =>
        Gen.Select(Gen.Enum<TextGranularity>(), FuzzValues.Text, FuzzValues.Int).Sample(
            static (granularity, text, place) =>
            {
                var span = TextBoundaries.At((text ?? string.Empty).AsSpan(), place, granularity);
                if (span.Start < 0 || span.End < span.Start || span.End > (text ?? string.Empty).Length)
                {
                    throw new InvalidOperationException($"{granularity} gave {span} for a text of {(text ?? string.Empty).Length} characters.");
                }
            },
            iter: FuzzCounts.Iterations);
}
