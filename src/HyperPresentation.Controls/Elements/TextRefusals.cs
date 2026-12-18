// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Chooses the words a screen reader speaks when a text field keeps out part of an edit.</summary>
public static class TextRefusals
{
    /// <summary>Gets the words for a refusal: the field's own <see cref="TextField.RefusalMessage"/>, or a plain one for the cause.</summary>
    /// <param name="field">The field.</param>
    /// <param name="cause">What was refused.</param>
    /// <returns>The words.</returns>
    public static string MessageFor(TextField field, TextRefusal cause)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (field.RefusalMessage.Length > 0)
        {
            return field.RefusalMessage;
        }

        if ((cause & TextRefusal.Character) != 0)
        {
            return CharacterMessage(field.CharacterSet);
        }

        return (cause & TextRefusal.Length) != 0 ? "The text is at its longest." : "That change is not allowed.";
    }

    /// <summary>Gets the words for a character a named set does not allow.</summary>
    /// <param name="set">The set.</param>
    /// <returns>The words.</returns>
    private static string CharacterMessage(TextCharacterSet set) => set switch
    {
        TextCharacterSet.Digits => "Only digits are allowed.",
        TextCharacterSet.Letters => "Only letters are allowed.",
        TextCharacterSet.LettersOrDigits => "Only letters and digits are allowed.",
        TextCharacterSet.Hexadecimal => "Only hexadecimal digits are allowed.",
        TextCharacterSet.DecimalNumber => "Only numbers are allowed.",
        TextCharacterSet.PrintableAscii => "Only plain keyboard characters are allowed.",
        _ => "That character is not allowed.",
    };
}
