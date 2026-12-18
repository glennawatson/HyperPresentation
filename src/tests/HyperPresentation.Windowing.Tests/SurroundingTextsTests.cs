// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the cutting and counting of the text around a cursor.</summary>
public sealed class SurroundingTextsTests
{
    /// <summary>The longest text a property tries.</summary>
    private const int LongestText = 40;

    /// <summary>A place or count past anything in the text.</summary>
    private const int Wild = 100;

    /// <summary>A text that fits is given whole, as the same string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Around_ShortText_IsItself()
    {
        const string Text = "abc";

        var part = SurroundingTexts.Around(Text, 1, Text.Length, Wild);

        await Assert.That(ReferenceEquals(part.Text, Text)).IsTrue();
        await Assert.That(part).IsEqualTo(new(Text, 0, 1, Text.Length));
    }

    /// <summary>
    /// The part is a piece of the text holding the cursor, within the bytes allowed, and splits no surrogate pair; counting back and
    /// forward in it stays inside it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsCutAndCountedInside()
    {
        var checkedCases = 0;
        var text = Gen.OneOf(Gen.Const("a"), Gen.Const("é"), Gen.Const("€"), Gen.Const("\U0001F600"), Gen.Const("\uD800"), Gen.Const("\uDC00"))
            .Array[0, LongestText]
            .Select(string.Concat);

        Gen.Select(text, Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild])
            .Sample(
                (whole, cursor, anchor, bytes, count) =>
                {
                    checkedCases++;
                    var part = SurroundingTexts.Around(whole, cursor, anchor, bytes);
                    var piece = whole.AsSpan(part.Start, part.Text.Length).SequenceEqual(part.Text);
                    var placed = part.Cursor >= 0 && part.Cursor <= part.Text.Length && part.Anchor >= 0 && part.Anchor <= part.Text.Length;
                    var sized = Encoding.UTF8.GetByteCount(part.Text) <= Math.Max(0, bytes);
                    var before = SurroundingTexts.UnitsBefore(part.Text, part.Cursor, count);
                    var after = SurroundingTexts.UnitsAfter(part.Text, part.Cursor, count);
                    var counted = before >= 0 && before <= part.Cursor && after >= 0 && after <= part.Text.Length - part.Cursor;
                    return piece && placed && sized && counted && !Splits(whole, part.Start) && !Splits(whole, part.Start + part.Text.Length);
                },
                iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Tells whether a place is in the middle of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="at">The place.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Splits(string text, int at) => at > 0 && at < text.Length && char.IsSurrogatePair(text[at - 1], text[at]);
}
