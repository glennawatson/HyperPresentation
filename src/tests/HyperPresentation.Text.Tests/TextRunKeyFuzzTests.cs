// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives run keys any text, style and colour.</summary>
public sealed class TextRunKeyFuzzTests
{
    /// <summary>Gets run keys of any text, style and colour.</summary>
    private static Gen<TextRunKey> Keys { get; } = Gen.Select(FuzzNumbers.Word, TextStyleFuzzTests.Styles, FuzzNumbers.Mask, static (text, style, color) => new TextRunKey(text, style, color));

    /// <summary>Verifies a key keeps its parts and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, TextStyleFuzzTests.Styles, FuzzNumbers.Mask).Sample(
            (text, style, color) =>
            {
                _ = cases.Add();
                var key = new TextRunKey(text, style, color);
                var copy = new TextRunKey(new(text.AsSpan()), style, color);
                var (deconstructedText, deconstructedStyle, deconstructedColor) = key;
                return key.Text == text && key.Style == style && key.Color == color
                    && deconstructedText == text && deconstructedStyle == style && deconstructedColor == color
                    && key == copy && key.GetHashCode() == copy.GetHashCode()
                    && key != key with { Text = $"{text}x" } && key != key with { Color = color + 1 }
                    && key != key with { Style = style with { Size = style.Size + 1 } };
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
        Keys.Equality();

        await Assert.That(new TextRunKey(string.Empty, default, 0)).IsEqualTo(new(string.Empty, default, 0));
    }
}
