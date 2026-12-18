// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the text range units have distinct names and numbers, and that every one expands a place of any text to a span inside it.</summary>
public sealed class TextRangeUnitFuzzTests
{
    /// <summary>Fuzzes the units: every unit has its own name and number, and a name or a number is read back as the unit it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyUnit_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<TextRangeUnit>();

    /// <summary>Fuzzes the use of each unit: a place of any text expands to a span inside the text, in order, and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyUnit_ExpandsToASpanInsideAnyText() =>
        Gen.Select(Gen.Enum<TextRangeUnit>(), FuzzValues.Text, FuzzValues.Int).Sample(
            static (unit, text, place) =>
            {
                var content = text ?? string.Empty;
                var span = TextRanges.Expand(content.AsSpan(), place, unit);
                if (span.Start < 0 || span.End < span.Start || span.End > content.Length)
                {
                    throw new InvalidOperationException($"{unit} gave {span} for a text of {content.Length} characters.");
                }
            },
            iter: FuzzCounts.Iterations);
}
