// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives width keys any text and style.</summary>
public sealed class TextWidthKeyFuzzTests
{
    /// <summary>Verifies a key keeps its parts and is compared by both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, TextStyleFuzzTests.Styles).Sample(
            (text, style) =>
            {
                _ = cases.Add();
                var key = new TextWidthKey(text, style);
                var copy = new TextWidthKey(new(text.AsSpan()), style);
                var (deconstructedText, deconstructedStyle) = key;
                return key.Text == text && key.Style == style && deconstructedText == text && deconstructedStyle == style
                    && key == copy && key.GetHashCode() == copy.GetHashCode()
                    && key != key with { Text = $"{text}x" } && key != key with { Style = style with { Size = style.Size + 1 } };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of keys follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeys_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Word, TextStyleFuzzTests.Styles, static (text, style) => new TextWidthKey(text, style)).Equality();

        await Assert.That(new TextWidthKey(string.Empty, default)).IsEqualTo(new(string.Empty, default));
    }
}
