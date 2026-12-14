// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes input masks: any mask, any text, any edit.</summary>
public sealed class TextMaskFuzzTests
{
    /// <summary>The longest mask or text.</summary>
    private const int Longest = 10;

    /// <summary>The most edits.</summary>
    private const int MostEdits = 8;

    /// <summary>The character an empty place shows.</summary>
    private const char Prompt = '_';

    /// <summary>Gets a mask.</summary>
    private static Gen<string> Masks { get; } = Gen.Char["09L?Aa&C\\-./: x"].Array[0, Longest].Select(string.Concat);

    /// <summary>Gets text, with characters of every sort, among them a pair outside the basic plane.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Gen.Const("a"), Gen.Const("1"), Gen.Const("_"), Gen.Const("-"), Gen.Const("\u0001"), Gen.Const("😀"), Gen.Const("é"), Gen.Const(" "))
        .Array[0, Longest + Longest]
        .Select(string.Concat);

    /// <summary>Gets one edit.</summary>
    private static Gen<Edit> Edits { get; } = Gen.Select(Gen.Int[0, 1 + 1], Gen.Int[0, Longest], Gen.Int[0, Longest], Texts, static (kind, start, length, text) => new Edit(kind, start, length, text));

    /// <summary>Verifies any text put into any mask keeps the mask's shape, through any edits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyEdits_KeepTheMasksShape()
    {
        var checkedCases = 0;
        Gen.Select(Masks, Texts, Edits.Array[0, MostEdits]).Sample(
            (mask, text, edits) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return HoldsShape(mask, text, edits);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Applies a mask and edits it.</summary>
    /// <param name="mask">The mask.</param>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits.</param>
    /// <returns><see langword="true"/> when the shape held.</returns>
    private static bool HoldsShape(string mask, string text, Edit[] edits)
    {
        var slots = TextMasks.Parse(mask);
        var shaped = TextMasks.Apply(slots, text);
        var held = shaped.Length == slots.Length && TextMasks.Entered(slots, shaped).Length <= slots.Length && TextMasks.Entered(slots, text).Length <= slots.Length;
        _ = TextMasks.IsComplete(slots, shaped);
        held &= TextMasks.IsComplete(slots, shaped) || shaped.Contains(Prompt, StringComparison.Ordinal);
        Refusals.Allow(() => _ = TextMasks.IsComplete(slots, text));

        using var field = new TextField { Mask = mask, Text = text };
        foreach (var edit in edits)
        {
            var start = Math.Min(edit.Start, field.Text.Length);
            Refusals.Allow(() =>
            {
                field.Select(start, Math.Min(edit.Length % (1 + 1 + 1), field.Text.Length - start));
                if (edit.Kind == 0)
                {
                    TextMasks.Replace(field, edit.Text);
                }
                else
                {
                    TextMasks.Delete(field, edit.Kind == 1);
                }
            });
            held &= field.MaskSlots.Length == 0 || field.Text.Length == field.MaskSlots.Length;
            held &= field.IsMaskComplete || field.MaskSlots.Length > 0;
            _ = field.EnteredText;
        }

        return held;
    }

    /// <summary>One edit.</summary>
    /// <param name="Kind">Typing, Backspace or Delete.</param>
    /// <param name="Start">Where the selection starts.</param>
    /// <param name="Length">How long it is.</param>
    /// <param name="Text">What is typed.</param>
    private sealed record Edit(int Kind, int Start, int Length, string Text);
}
