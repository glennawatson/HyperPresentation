// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Keeps a masked text field's text in the shape of its mask, as a masked text box does: each place holds a typed character or the
/// prompt, literals stay where the mask puts them, typing fills the next place that takes the character, and deleting empties
/// places rather than closing them up.
/// </summary>
public static class TextMasks
{
    /// <summary>The character an empty place shows.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const char Prompt = '_';

    /// <summary>The character that makes the next mask character a literal.</summary>
    private const char Escape = '\\';

    /// <summary>Reads a mask into its places.</summary>
    /// <param name="mask">The mask, such as <c>(000) 000-0000</c>.</param>
    /// <returns>The places; empty for no mask.</returns>
    public static MaskSlot[] Parse(string mask)
    {
        ArgumentNullException.ThrowIfNull(mask);
        var slots = new List<MaskSlot>(mask.Length);
        for (var i = 0; i < mask.Length; i++)
        {
            var character = mask[i];
            if (character == Escape && i + 1 < mask.Length)
            {
                i++;
                slots.Add(new(MaskSlotKind.Literal, mask[i]));
                continue;
            }

            slots.Add(new(KindOf(character), character));
        }

        return [.. slots];
    }

    /// <summary>Puts text into a mask's places in order: literals are written by the mask, and characters a place does not take are dropped.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="text">The text.</param>
    /// <returns>The text in the mask's shape.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Apply(MaskSlot[] slots, string text) => Apply(slots, text, TextRules.None);

    /// <summary>Puts text into a mask's places in order, as <see cref="Apply(MaskSlot[], string)"/> does, taking only the characters the rules allow, in the case they ask for.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="text">The text.</param>
    /// <param name="rules">The field's rules; a place takes a character only when the character passes them as well as the place.</param>
    /// <returns>The text in the mask's shape.</returns>
    public static string Apply(MaskSlot[] slots, string text, TextRules rules)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(rules);
        var shaped = new char[slots.Length];
        var next = 0;
        for (var i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot.Kind == MaskSlotKind.Literal)
            {
                shaped[i] = slot.Literal;
                next += next < text.Length && text[next] == slot.Literal ? 1 : 0;
                continue;
            }

            shaped[i] = Prompt;
            while (next < text.Length)
            {
                var character = TextInputRules.Cased(rules.Casing, text[next]);
                next++;
                if (character != Prompt && !Takes(slot.Kind, character, rules))
                {
                    continue;
                }

                shaped[i] = character;
                break;
            }
        }

        return new(shaped);
    }

    /// <summary>Types text into a masked field in place of the selection, one character at a time.</summary>
    /// <param name="field">The field.</param>
    /// <param name="insert">The text.</param>
    /// <exception cref="ArgumentException">The field has no mask.</exception>
    public static void Replace(TextField field, ReadOnlySpan<char> insert)
    {
        var slots = MaskOf(field);
        var shaped = field.Text.ToCharArray();
        var caret = Clear(slots, shaped, field.SelectionStart, field.SelectionLength);
        foreach (var rune in insert.EnumerateRunes())
        {
            caret = Type(slots, shaped, caret, rune);
        }

        field.Edit(new(shaped), caret);
    }

    /// <summary>Empties the selection's places, or the place before the caret for Backspace or after it for Delete.</summary>
    /// <param name="field">The field.</param>
    /// <param name="backward">Whether the key was Backspace.</param>
    /// <exception cref="ArgumentException">The field has no mask.</exception>
    public static void Delete(TextField field, bool backward)
    {
        var slots = MaskOf(field);
        var shaped = field.Text.ToCharArray();
        if (field.SelectionLength > 0)
        {
            var start = Clear(slots, shaped, field.SelectionStart, field.SelectionLength);
            field.Edit(new(shaped), start);
            return;
        }

        var place = backward ? Editable(slots, field.Caret - 1, -1) : Editable(slots, field.Caret, 1);
        if (place < 0)
        {
            return;
        }

        shaped[place] = Prompt;
        field.Edit(new(shaped), backward ? place : field.Caret);
    }

    /// <summary>Gets whether every place the user must fill holds a character.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="text">The text, in the mask's shape.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    /// <exception cref="ArgumentException">The text is not in the mask's shape.</exception>
    public static bool IsComplete(MaskSlot[] slots, string text)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(text);

        // A field keeps its text in the mask's shape: setting the mask, the text or an edit puts it there.
        if (text.Length != slots.Length)
        {
            throw new ArgumentException("The text is not in the mask's shape.", nameof(text));
        }

        for (var i = 0; i < slots.Length; i++)
        {
            if (IsRequired(slots[i].Kind) && text[i] == Prompt)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the characters typed into a mask's places, without its literals or empty places.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="text">The text, in the mask's shape.</param>
    /// <returns>The characters.</returns>
    public static string Entered(MaskSlot[] slots, string text)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(text);
        var entered = new StringBuilder(slots.Length);
        for (var i = 0; i < slots.Length && i < text.Length; i++)
        {
            if (slots[i].Kind != MaskSlotKind.Literal && text[i] != Prompt)
            {
                _ = entered.Append(text[i]);
            }
        }

        return entered.ToString();
    }

    /// <summary>Gets a masked field's places, checking its text is in their shape.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The places.</returns>
    /// <exception cref="ArgumentException">The field has no mask, or its text is not in the mask's shape.</exception>
    private static MaskSlot[] MaskOf(TextField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        var slots = field.MaskSlots;
        if (slots.Length == 0 || field.Text.Length != slots.Length)
        {
            throw new ArgumentException("The field has no mask.", nameof(field));
        }

        return slots;
    }

    /// <summary>Gets what a mask character asks for.</summary>
    /// <param name="character">The mask character.</param>
    /// <returns>The kind of place.</returns>
    private static MaskSlotKind KindOf(char character) => character switch
    {
        '0' => MaskSlotKind.Digit,
        '9' => MaskSlotKind.OptionalDigit,
        'L' => MaskSlotKind.Letter,
        '?' => MaskSlotKind.OptionalLetter,
        'A' => MaskSlotKind.LetterOrDigit,
        'a' => MaskSlotKind.OptionalLetterOrDigit,
        '&' => MaskSlotKind.Any,
        'C' => MaskSlotKind.OptionalAny,
        _ => MaskSlotKind.Literal,
    };

    /// <summary>Gets whether a place takes a character.</summary>
    /// <param name="kind">The place's kind.</param>
    /// <param name="character">The character.</param>
    /// <param name="rules">The field's rules. A place never takes half of a surrogate pair, so the character is always a whole rune when they are asked.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Takes(MaskSlotKind kind, char character, TextRules rules) =>
        Takes(kind, character) && (!rules.IsActive || TextInputRules.Allows(rules, new(character)));

    /// <summary>Gets whether a place takes a character.</summary>
    /// <param name="kind">The place's kind.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Takes(MaskSlotKind kind, char character) => kind switch
    {
        MaskSlotKind.Digit or MaskSlotKind.OptionalDigit => char.IsAsciiDigit(character),
        MaskSlotKind.Letter or MaskSlotKind.OptionalLetter => char.IsLetter(character),
        MaskSlotKind.LetterOrDigit or MaskSlotKind.OptionalLetterOrDigit => char.IsLetterOrDigit(character),

        // Literals never reach here, so what is left takes any character a person can type.
        _ => !char.IsControl(character) && !char.IsSurrogate(character),
    };

    /// <summary>Gets whether the user must fill a place.</summary>
    /// <param name="kind">The place's kind.</param>
    /// <returns><see langword="true"/> when they must.</returns>
    private static bool IsRequired(MaskSlotKind kind) => kind is MaskSlotKind.Digit or MaskSlotKind.Letter or MaskSlotKind.LetterOrDigit or MaskSlotKind.Any;

    /// <summary>Empties the places of a run of the text.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="shaped">The text.</param>
    /// <param name="start">The run's start.</param>
    /// <param name="length">The run's length.</param>
    /// <returns>The run's start, where the caret goes.</returns>
    private static int Clear(MaskSlot[] slots, char[] shaped, int start, int length)
    {
        for (var i = start; i < start + length && i < shaped.Length; i++)
        {
            if (slots[i].Kind != MaskSlotKind.Literal)
            {
                shaped[i] = Prompt;
            }
        }

        return start;
    }

    /// <summary>
    /// Types one character at a place: a literal the mask has there is stepped over, and the character goes in the next place that
    /// takes it. A character no place takes is left out.
    /// </summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="shaped">The text.</param>
    /// <param name="caret">Where the character is typed.</param>
    /// <param name="rune">The character.</param>
    /// <returns>The caret after it.</returns>
    private static int Type(MaskSlot[] slots, char[] shaped, int caret, Rune rune)
    {
        if (!rune.IsBmp)
        {
            return caret;
        }

        var character = (char)rune.Value;
        for (var place = caret; place < slots.Length; place++)
        {
            var slot = slots[place];
            if (slot.Kind == MaskSlotKind.Literal)
            {
                if (slot.Literal == character)
                {
                    return place + 1;
                }

                continue;
            }

            if (!Takes(slot.Kind, character))
            {
                return caret;
            }

            shaped[place] = character;
            return place + 1;
        }

        return caret;
    }

    /// <summary>Finds the nearest place the user types into, from a place in one direction.</summary>
    /// <param name="slots">The mask's places.</param>
    /// <param name="from">The first place to look at.</param>
    /// <param name="step">1 to look forward, -1 to look back.</param>
    /// <returns>The place, or -1 when there is none.</returns>
    private static int Editable(MaskSlot[] slots, int from, int step)
    {
        for (var place = from; place >= 0 && place < slots.Length; place += step)
        {
            if (slots[place].Kind != MaskSlotKind.Literal)
            {
                return place;
            }
        }

        return -1;
    }
}
