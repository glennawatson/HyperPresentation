// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a sparkline says which way its values went, skips values that are not numbers, and moves its version when its data changes.</summary>
public sealed class SparklineMemberTests
{
    /// <summary>The longest list of values the fuzz test makes.</summary>
    private const int MostValues = 10;

    /// <summary>The words a sparkline uses for a list that ended higher.</summary>
    private const string Rising = "rising";

    /// <summary>The words a sparkline uses for a list that ended lower.</summary>
    private const string Falling = "falling";

    /// <summary>The words a sparkline uses for a list that ended where it began.</summary>
    private const string Steady = "steady";

    /// <summary>The words a sparkline uses when it has no value.</summary>
    private const string NoValues = "no values";

    /// <summary>Verifies that a sparkline with no values says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Summary_WithNoValues_SaysSo()
    {
        using var spark = new Sparkline();

        await Assert.That(spark.Summary).IsEqualTo(NoValues);
    }

    /// <summary>Verifies that the summary names the span of the values and which way they went.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="middle">The value between.</param>
    /// <param name="last">The last value.</param>
    /// <param name="way">The words expected for the way they went.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1.0, 9.0, 4.0, Rising)]
    [Arguments(4.0, 0.0, 1.0, Falling)]
    [Arguments(3.0, 8.0, 3.0, Steady)]
    public async Task Summary_NamesTheSpanAndTheWay(double first, double middle, double last, string way)
    {
        using var spark = new Sparkline { Values = [first, middle, last] };

        await Assert.That(spark.Summary).EndsWith(way);
    }

    /// <summary>Verifies that values that are not numbers are skipped, and the words are replaceable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Summary_SkipsValuesThatAreNotNumbers_AndUsesTheWordsGiven()
    {
        using var spark = new Sparkline { Values = [double.NaN, 0, double.PositiveInfinity, 1], RisingText = "up", Text = "Visitors" };

        using (Assert.Multiple())
        {
            await Assert.That(spark.Summary).StartsWith("Visitors: ");
            await Assert.That(spark.Summary).EndsWith("up");
        }
    }

    /// <summary>Verifies that new values and a refresh move the version, and setting the same list again does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Version_MovesWhenTheValuesChange()
    {
        double[] values = [1, 2];
        using var spark = new Sparkline { Values = values };
        var first = spark.Version;

        spark.Values = values;
        var unchanged = spark.Version;
        spark.Refresh();

        using (Assert.Multiple())
        {
            await Assert.That(unchanged).IsEqualTo(first);
            await Assert.That(spark.Version).IsGreaterThan(first);
        }
    }

    /// <summary>Verifies that for any values, the summary's way matches the first and last numbers, and a list of no numbers gives the no values words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_SummariseTheWayTheNumbersWent()
    {
        var cases = 0;
        PropertyValues.Double.Array[0, MostValues].Sample(
            values =>
            {
                _ = Interlocked.Increment(ref cases);
                using var spark = new Sparkline { Values = values };
                double[] numbers = [.. values.Where(double.IsFinite)];
                if (numbers.Length == 0)
                {
                    return spark.Summary == NoValues;
                }

                var way = numbers[^1].CompareTo(numbers[0]) switch
                {
                    > 0 => Rising,
                    < 0 => Falling,
                    _ => Steady,
                };
                return spark.Summary.EndsWith(way, StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the summary of a sparkline as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheSummaryAsItWas() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Sparkline { Values = [0, 1, 0, 1] },
            static spark => spark.Summary.EndsWith(Rising, StringComparison.Ordinal))).IsTrue();
}
