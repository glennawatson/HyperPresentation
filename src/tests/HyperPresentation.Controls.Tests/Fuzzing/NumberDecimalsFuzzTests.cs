// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how many decimals the property grid's number editors show for a value written as text.</summary>
public sealed class NumberDecimalsFuzzTests
{
    /// <summary>The most decimals a number box shows.</summary>
    private const int MostDecimals = 6;

    /// <summary>The decimals tried past the most, which the editor does not show.</summary>
    private const int ExtraDecimals = 3;

    /// <summary>Verifies that a value with no point has no decimals, and one with a point has the digits after the first point, never more than the most a number box shows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DecimalsOf_AnyText_CountsTheCharactersAfterTheFirstPointUpToTheMost()
    {
        var checkedCases = 0;
        Gen.String.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var point = text.IndexOf('.', StringComparison.Ordinal);
                var expected = point < 0 ? 0 : Math.Min(text.Length - point - 1, MostDecimals);
                var decimals = NumberDecimals.DecimalsOf(text);
                return decimals == expected && decimals is >= 0 and <= MostDecimals;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a number written with a fixed count of decimals reads back as that count, up to the most.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DecimalsOf_AFormattedNumber_ReadsBackItsDecimals()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[-1_000_000, 1_000_000], Gen.Int[0, MostDecimals + ExtraDecimals]).Sample(
            (number, decimals) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = number.ToString($"F{decimals}", System.Globalization.CultureInfo.InvariantCulture);
                return NumberDecimals.DecimalsOf(text) == Math.Min(decimals, MostDecimals);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a missing value is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DecimalsOf_MissingValue_IsRefused() =>
        await Assert.That(static () => NumberDecimals.DecimalsOf(null!)).Throws<ArgumentNullException>();
}
