// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the key comparer any two keys, keys made of buffers, and objects that are not keys.</summary>
public sealed class TextKeyComparerFuzzTests
{
    /// <summary>The highest kind of object <see cref="Pick"/> gives, counting from zero.</summary>
    private const int KindCount = 4;

    /// <summary>The kind that is a width key.</summary>
    private const int WidthKeyKind = 2;

    /// <summary>The kind that is a string.</summary>
    private const int StringKind = 3;

    /// <summary>Gets a key and a second key that shares some of its parts, so equal and unequal pairs both turn up.</summary>
    private static Gen<RunPair> RunPairs { get; } = Gen.Select(
        FuzzNumbers.Word,
        TextStyleFuzzTests.Styles,
        FuzzNumbers.Mask,
        Gen.Bool,
        Gen.Bool,
        Gen.Bool,
        static (text, style, color, sameText, sameStyle, sameColor) => new RunPair(
            new(text, style, color),
            new(sameText ? text : $"{text}x", sameStyle ? style : style with { Size = style.Size + 1 }, sameColor ? color : color + 1)));

    /// <summary>Verifies run keys are equal exactly when their text, style and colour are, equal keys hash alike, and the key of a buffer agrees with the key of its string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunKeys_AreEqualOnlyWhenEveryPartIs()
    {
        var cases = new CaseCount();
        var comparer = TextKeyComparer.Instance;
        IEqualityComparer objects = comparer;
        RunPairs.Sample(
            pair =>
            {
                _ = cases.Add();
                var expected = pair.First.Text == pair.Second.Text && pair.First.Style == pair.Second.Style && pair.First.Color == pair.Second.Color;
                var span = new TextRunSpanKey(pair.First.Text.AsSpan(), pair.First.Style, pair.First.Color);
                return comparer.Equals(pair.First, pair.Second) == expected
                    && comparer.Equals(pair.Second, pair.First) == expected
                    && objects.Equals(pair.First, pair.Second) == expected
                    && (!expected || comparer.GetHashCode(pair.First) == comparer.GetHashCode(pair.Second))
                    && comparer.Equals(span, pair.First)
                    && comparer.Equals(span, pair.Second) == expected
                    && comparer.GetHashCode(span) == comparer.GetHashCode(pair.First)
                    && objects.GetHashCode(pair.First) == comparer.GetHashCode(pair.First)
                    && ((IAlternateEqualityComparer<TextRunSpanKey, TextRunKey>)comparer).Create(span) == pair.First;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies width keys are equal exactly when their text and style are, equal keys hash alike, and the key of a buffer agrees with the key of its string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWidthKeys_AreEqualOnlyWhenEveryPartIs()
    {
        var cases = new CaseCount();
        var comparer = TextKeyComparer.Instance;
        IEqualityComparer objects = comparer;
        RunPairs.Sample(
            pair =>
            {
                _ = cases.Add();
                var first = new TextWidthKey(pair.First.Text, pair.First.Style);
                var second = new TextWidthKey(pair.Second.Text, pair.Second.Style);
                var expected = first.Text == second.Text && first.Style == second.Style;
                var span = new TextWidthSpanKey(first.Text.AsSpan(), first.Style);
                return comparer.Equals(first, second) == expected
                    && objects.Equals(first, second) == expected
                    && (!expected || comparer.GetHashCode(first) == comparer.GetHashCode(second))
                    && comparer.Equals(span, first)
                    && comparer.Equals(span, second) == expected
                    && comparer.GetHashCode(span) == comparer.GetHashCode(first)
                    && objects.GetHashCode(first) == comparer.GetHashCode(first)
                    && ((IAlternateEqualityComparer<TextWidthSpanKey, TextWidthKey>)comparer).Create(span) == first;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a dictionary that uses the comparer finds a key by the text in a buffer exactly when it holds the same key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDictionary_FindsKeysByBufferText()
    {
        var cases = new CaseCount();
        RunPairs.Sample(
            pair =>
            {
                _ = cases.Add();
                var dictionary = new Dictionary<TextRunKey, int>(TextKeyComparer.Instance) { [pair.First] = 1 };
                var lookup = dictionary.GetAlternateLookup<TextRunSpanKey>();
                var found = lookup.TryGetValue(new(pair.Second.Text.AsSpan(), pair.Second.Style, pair.Second.Color), out var value);
                return found == (pair.First == pair.Second) && (!found || value == 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the non-generic comparer refuses a key of one kind against another, and an object that is not a key, with the documented exceptions only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMixOfObjects_IsComparedOrRefusedAsAnArgument()
    {
        var cases = new CaseCount();
        IEqualityComparer objects = TextKeyComparer.Instance;
        Gen.Select(RunPairs, Gen.Int[0, KindCount], Gen.Int[0, KindCount]).Sample(
            (pair, firstKind, secondKind) =>
            {
                _ = cases.Add();
                var first = Pick(pair, firstKind);
                var second = Pick(pair, secondKind);
                var comparable = (first is null && second is null) || (first is TextRunKey && second is TextRunKey) || (first is TextWidthKey && second is TextWidthKey);
                try
                {
                    _ = objects.Equals(first, second);
                    return comparable;
                }
                catch (ArgumentException)
                {
                    return !comparable;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the non-generic hash refuses null and an object that is not a key, with the documented exceptions only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyObject_IsHashedOrRefusedAsAnArgument()
    {
        var cases = new CaseCount();
        IEqualityComparer objects = TextKeyComparer.Instance;
        Gen.Select(RunPairs, Gen.Int[0, KindCount]).Sample(
            (pair, kind) =>
            {
                _ = cases.Add();
                var value = Pick(pair, kind);
                try
                {
                    _ = objects.GetHashCode(value!);
                    return value is TextRunKey or TextWidthKey;
                }
                catch (ArgumentNullException)
                {
                    return value is null;
                }
                catch (ArgumentException)
                {
                    return value is not (null or TextRunKey or TextWidthKey);
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the comparer is the one shared instance, and holds no state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Instance_IsShared() =>
        await Assert.That(TextKeyComparer.Instance).IsSameReferenceAs(TextKeyComparer.Instance);

    /// <summary>Picks an object of a kind: a missing one, a run key, a width key, a string, or a number.</summary>
    /// <param name="pair">The keys to pick from.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The object.</returns>
    private static object? Pick(RunPair pair, int kind) => kind switch
    {
        0 => null,
        1 => pair.First,
        WidthKeyKind => new TextWidthKey(pair.First.Text, pair.First.Style),
        StringKind => pair.First.Text,
        _ => pair.First.Color,
    };

    /// <summary>Two run keys.</summary>
    /// <param name="First">The first key.</param>
    /// <param name="Second">The second key, which shares some parts with the first.</param>
    private sealed record RunPair(TextRunKey First, TextRunKey Second);
}
