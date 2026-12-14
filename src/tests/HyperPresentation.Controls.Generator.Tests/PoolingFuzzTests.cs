// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Generator.Pooling;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the generator's pooled builders and array equality against the framework's own, over any run of calls.</summary>
public sealed class PoolingFuzzTests
{
    /// <summary>The most calls on one builder.</summary>
    private const int MostCalls = 24;

    /// <summary>The longest text appended, past a fragment's room.</summary>
    private const int LongestText = 400;

    /// <summary>A call on a string builder.</summary>
    private enum TextCall
    {
        /// <summary>Appends text or nothing.</summary>
        Text = 0,

        /// <summary>Appends part of a text.</summary>
        Part = 1,

        /// <summary>Appends a character.</summary>
        Character = 2,

        /// <summary>Appends a number.</summary>
        Number = 3,

        /// <summary>Appends items joined.</summary>
        Joined = 4,

        /// <summary>Appends a line.</summary>
        Line = 5,

        /// <summary>Appends a line break.</summary>
        Break = 6,

        /// <summary>Empties the builder.</summary>
        Clear = 7,

        /// <summary>Gives the array back.</summary>
        Dispose = 8,
    }

    /// <summary>Gets one call.</summary>
    private static Gen<TextStep> TextSteps { get; } = Gen.Select(
        Gen.Enum<TextCall>(),
        Gen.OneOf(Gen.Const((string?)null), Gen.String[0, LongestText].Select(static text => (string?)text)),
        Gen.OneOf(Gen.Int, Gen.Const(int.MinValue)),
        static (call, text, number) => new TextStep(call, text, number));

    /// <summary>Verifies the pooled string builder writes what a string builder writes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAppends_WriteWhatAStringBuilderWrites()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, LongestText], TextSteps.Array[0, MostCalls]).Sample(
            (capacity, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pooled = capacity == 1 ? new PooledStringBuilder() : new PooledStringBuilder(capacity);
                var model = new StringBuilder();
                foreach (var step in steps)
                {
                    Apply(pooled, model, step);
                    if (pooled.Length != model.Length)
                    {
                        return false;
                    }
                }

                var expected = model.ToString();
                var same = pooled.ToString() == expected && pooled.ToStringAndReturn() == expected;
                pooled.Dispose();
                return same && pooled.Length == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the pooled array builder collects what a list collects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyItems_AreCollectedAsAListCollectsThem()
    {
        var checkedCases = 0;
        Gen.String.Array[0, LongestText].Sample(
            items =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var builder = new ArrayBuilder<string>();
                for (var i = 0; i < items.Length; i++)
                {
                    builder.Add(items[i]);
                    if (builder.Count != i + 1 || builder[i] != items[i])
                    {
                        return false;
                    }
                }

                var same = builder.ToArray().AsSpan().SequenceEqual(items) && builder.WrittenSpan.SequenceEqual(items);
                builder.Dispose();
                builder.Dispose();
                builder.Add("after");
                var reused = builder.Count == 1 && builder[0] == "after";
                builder.Dispose();
                return same && reused && builder.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies array equality and hashing agree with comparing the items in turn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyArrays_AreEqualWhenTheirItemsAre()
    {
        var checkedCases = 0;
        var items = Gen.OneOf(Gen.Const((string?)null), Gen.OneOf("a", "b").Select(static value => (string?)value));
        var arrays = Gen.OneOf(Gen.Const((string?[]?)null), items.Array[0, 3].Select(static array => (string?[]?)array));
        Gen.Select(arrays, arrays, Gen.Bool).Sample(
            (left, other, copy) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var right = copy ? left?.ToArray() : other;
                var expected = left is null ? right is null : right is not null && left.SequenceEqual(right);
                var hashes = ArrayEquality.Hash(left) == ArrayEquality.Hash(right);
                var compared = left is null || right is null
                    || (ArrayComparer<string?>.Instance.Equals(left, right) == expected && ArrayComparer<string?>.Instance.GetHashCode(left) == ArrayEquality.Hash(left));
                return ArrayEquality.Equal(left, right) == expected
                    && ArrayEquality.Equal(left, left)
                    && (!expected || hashes)
                    && compared
                    && ArrayEquality.Combine(ArrayEquality.Hash(left), ArrayEquality.Hash(right)) == ArrayEquality.Combine(ArrayEquality.Hash(left), ArrayEquality.Hash(right));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes one call on both builders.</summary>
    /// <param name="pooled">The pooled builder.</param>
    /// <param name="model">The string builder.</param>
    /// <param name="step">The call.</param>
    private static void Apply(PooledStringBuilder pooled, StringBuilder model, TextStep step)
    {
        var text = step.Text ?? string.Empty;
        var start = (int)((uint)step.Number % (uint)(text.Length + 1));
        switch (step.Call)
        {
            case TextCall.Text:
            {
                _ = pooled.Append(step.Text);
                _ = model.Append(step.Text);
                break;
            }

            case TextCall.Part:
            {
                _ = pooled.Append(text, start, text.Length - start);
                _ = model.Append(text, start, text.Length - start);
                break;
            }

            case TextCall.Character:
            {
                _ = pooled.Append((char)step.Number);
                _ = model.Append((char)step.Number);
                break;
            }

            case TextCall.Number:
            {
                _ = pooled.Append(step.Number);
                _ = model.Append(step.Number.ToString(CultureInfo.InvariantCulture));
                break;
            }

            default:
            {
                ApplyOther(pooled, model, step);
                break;
            }
        }
    }

    /// <summary>Makes one call that writes lines, joins or empties on both builders.</summary>
    /// <param name="pooled">The pooled builder.</param>
    /// <param name="model">The string builder.</param>
    /// <param name="step">The call.</param>
    private static void ApplyOther(PooledStringBuilder pooled, StringBuilder model, TextStep step)
    {
        var text = step.Text ?? string.Empty;
        switch (step.Call)
        {
            case TextCall.Joined:
            {
                var parts = text.Split(' ');
                _ = pooled.AppendJoined(", ", parts);
                _ = model.AppendJoin(", ", parts);
                break;
            }

            case TextCall.Line:
            {
                _ = pooled.AppendLine(step.Text);
                _ = model.Append(step.Text).Append('\n');
                break;
            }

            case TextCall.Break:
            {
                _ = pooled.AppendLine();
                _ = model.Append('\n');
                break;
            }

            case TextCall.Clear:
            {
                pooled.Clear();
                _ = model.Clear();
                break;
            }

            default:
            {
                pooled.Dispose();
                _ = model.Clear();
                break;
            }
        }
    }

    /// <summary>One call on a string builder.</summary>
    /// <param name="Call">The call.</param>
    /// <param name="Text">The text.</param>
    /// <param name="Number">The number.</param>
    private sealed record TextStep(TextCall Call, string? Text, int Number);
}
