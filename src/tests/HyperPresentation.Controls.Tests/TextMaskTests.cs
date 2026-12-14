// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a masked text field keeps its text in the mask's shape through typing, deleting, pasting and text set from code.</summary>
public sealed class TextMaskTests
{
    /// <summary>A phone number mask.</summary>
    private const string Phone = "(000) 000-0000";

    /// <summary>The phone mask with nothing typed.</summary>
    private const string EmptyPhone = "(___) ___-____";

    /// <summary>The digits of a phone number.</summary>
    private const string Digits = "0212345678";

    /// <summary>The phone number in the mask's shape.</summary>
    private const string FullPhone = "(021) 234-5678";

    /// <summary>The most operations one property case runs.</summary>
    private const int MostSteps = 24;

    /// <summary>The place of the first digit after the area code.</summary>
    private const int Exchange = 6;

    /// <summary>Checks typing fills the places in turn, steps over literals and leaves out characters no place takes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typing_FillsThePlacesInTurn()
    {
        var field = new TextField { Mask = Phone };
        var edits = new List<string>();
        using var watch = field.TextChanged.SubscribeSafe(edits.Add);
        var empty = field.Text;
        var incomplete = field.IsMaskComplete;
        field.MoveCaret(0);

        ElementTextInput.Insert(field, new('x'));
        foreach (var digit in Digits)
        {
            ElementTextInput.Insert(field, new(digit));
        }

        ElementTextInput.Insert(field, new('9'));

        await Assert.That(empty).IsEqualTo(EmptyPhone);
        await Assert.That(incomplete).IsFalse();
        await Assert.That(field.Text).IsEqualTo(FullPhone);
        await Assert.That(field.IsMaskComplete).IsTrue();
        await Assert.That(field.EnteredText).IsEqualTo(Digits);
        await Assert.That(field.Caret).IsEqualTo(Phone.Length);
        await Assert.That(edits.Count).IsEqualTo(Digits.Length);
    }

    /// <summary>Checks Backspace and Delete empty one place each, and a selection empties its places but keeps its literals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Deleting_EmptiesPlaces()
    {
        var field = new TextField { Mask = Phone, Text = Digits };
        field.MoveCaret(Exchange);

        _ = ElementTextInput.Key(field, Key.Back);
        var backed = field.Text;
        var backCaret = field.Caret;
        field.MoveCaret(Exchange);
        _ = ElementTextInput.Key(field, Key.Delete);
        var deleted = field.Text;
        field.Select(0, Phone.Length);
        _ = ElementTextInput.Key(field, Key.Delete);
        var cleared = field.Text;
        field.MoveCaret(0);
        _ = ElementTextInput.Key(field, Key.Back);
        field.MoveCaret(Phone.Length);
        _ = ElementTextInput.Key(field, Key.Delete);

        await Assert.That(backed).IsEqualTo("(02_) 234-5678");
        await Assert.That(backCaret).IsEqualTo(Exchange - 1 - 1 - 1);
        await Assert.That(deleted).IsEqualTo("(02_) _34-5678");
        await Assert.That(cleared).IsEqualTo(EmptyPhone);
        await Assert.That(field.Text).IsEqualTo(EmptyPhone);
    }

    /// <summary>Checks text set from code, edited or pasted takes the mask's shape, and a mask set later reshapes the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_TakesTheMasksShape()
    {
        var field = new TextField { Text = Digits };
        var plain = field.EnteredText;
        field.Mask = Phone;
        var reshaped = field.Text;
        field.Text = "abc";
        var refused = field.Text;
        field.Text = FullPhone;
        var kept = field.Text;
        field.Edit("99", 1);
        var edited = field.Text;
        field.Select(0, Phone.Length);
        ElementTextInput.Paste(field, "021 234 5678");
        var pasted = field.Text;
        var clipboard = new MemoryClipboard();
        field.Select(1, 1 + 1);
        _ = ElementTextInput.Key(field, Key.X, KeyModifiers.Control, clipboard, default);
        var cut = field.Text;
        field.Mask = string.Empty;

        await Assert.That(plain).IsEqualTo(Digits);
        await Assert.That(reshaped).IsEqualTo(FullPhone);
        await Assert.That(refused).IsEqualTo(EmptyPhone);
        await Assert.That(kept).IsEqualTo(FullPhone);
        await Assert.That(edited).IsEqualTo("(99_) ___-____");
        await Assert.That(pasted).IsEqualTo(FullPhone);
        await Assert.That(clipboard.Text).IsEqualTo("02");
        await Assert.That(cut).IsEqualTo("(__1) 234-5678");
        await Assert.That(field.Text).IsEqualTo("(__1) 234-5678");
    }

    /// <summary>Checks the optional, letter, any-character and escaped places of a mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaskCharacters_TakeTheirKinds()
    {
        var optional = new TextField { Mask = "99/99" };
        var letters = new TextField { Mask = "LL?-Aa-&C" };
        var escaped = new TextField { Mask = "\\0-0\\" };
        var any = new TextField { Mask = "&&", Text = "\t\U0001F600ab" };
        letters.MoveCaret(0);
        ElementTextInput.Insert(letters, new('1'));
        var refusedDigit = letters.Text;
        ElementTextInput.Paste(letters, "éZb2x!y");
        var pasted = letters.Text;
        var complete = letters.IsMaskComplete;
        letters.Text = "éZ";
        ElementTextInput.Insert(letters, new(0x1F600));

        await Assert.That(any.Text).IsEqualTo("ab");
        await Assert.That(optional.IsMaskComplete).IsTrue();
        await Assert.That(optional.Text).IsEqualTo("__/__");
        await Assert.That(refusedDigit).IsEqualTo("___-__-__");
        await Assert.That(pasted).IsEqualTo("éZb-2x-!y");
        await Assert.That(complete).IsTrue();
        await Assert.That(letters.Text).IsEqualTo("éZ_-__-__");
        await Assert.That(escaped.Text).IsEqualTo("0-_\\");
        await Assert.That(TextMasks.Parse("A\\").Length).IsEqualTo(1 + 1);
    }

    /// <summary>
    /// Checks any edits on any mask keep the text as long as the mask, with every literal in its place and every other place empty or
    /// holding a character it takes.
    /// </summary>
    [Test]
    [Category("Fuzz")]
    public void AnyEdits_KeepTheMasksShape()
    {
        var masks = Gen.Char["09L?Aa&C()-/ .\\x"].Array[0, MostSteps].Select(static chars => new string(chars));
        var steps = Gen.Select(
            Gen.Int[0, 1 + 1 + 1 + 1 + 1],
            Gen.Int[-1, MostSteps],
            Gen.Int[0, MostSteps],
            Gen.Char["a1Z9 _-é)\\"],
            static (kind, at, length, character) => new MaskStep(kind, at, length, character));
        Gen.Select(masks, steps.Array[0, MostSteps]).Sample(static (mask, edits) =>
        {
            var field = new TextField { Mask = mask };
            foreach (var step in edits)
            {
                Apply(field, step);
            }

            return Fits(TextMasks.Parse(mask), field.Text);
        });
    }

    /// <summary>Does one edit on a field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="step">The edit.</param>
    private static void Apply(TextField field, MaskStep step)
    {
        switch (step.Kind)
        {
            case 0:
            {
                ElementTextInput.Insert(field, new(step.Character));
                break;
            }

            case 1:
            {
                _ = ElementTextInput.Key(field, Key.Back);
                break;
            }

            case 1 + 1:
            {
                _ = ElementTextInput.Key(field, Key.Delete);
                break;
            }

            case 1 + 1 + 1:
            {
                field.Select(step.At, step.Length);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                ElementTextInput.Paste(field, new(step.Character, step.Length));
                break;
            }

            default:
            {
                field.Text = new(step.Character, step.Length);
                break;
            }
        }
    }

    /// <summary>Gets whether text is in a mask's shape.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Fits(MaskSlot[] slots, string text)
    {
        if (slots.Length > 0 && text.Length != slots.Length)
        {
            return false;
        }

        for (var i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            var shaped = slot.Kind == MaskSlotKind.Literal ? text[i] == slot.Literal : text[i] == TextMasks.Prompt || TextMasks.Apply([slot], text[i].ToString()) != TextMasks.Prompt.ToString();
            if (!shaped)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One edit of a property case.</summary>
    /// <param name="Kind">Which edit: type, Backspace, Delete, select, paste or set.</param>
    /// <param name="At">Where a selection starts.</param>
    /// <param name="Length">How long a selection or text is.</param>
    /// <param name="Character">The character typed or repeated.</param>
    private sealed record MaskStep(int Kind, int At, int Length, char Character);
}
