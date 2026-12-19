// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Keeps places in composed text off the middle of a character.</summary>
internal static class ComposedOffsets
{
    /// <summary>Makes composed text safe to show: dots in a password field, and no control characters but a multi-line field's breaks.</summary>
    /// <param name="composed">The composed text, which another program gave.</param>
    /// <param name="kind">The field's kind.</param>
    /// <returns>Text of the same length, so positions in it still hold.</returns>
    internal static string Safe(string composed, TextFieldKind kind)
    {
        if (kind == TextFieldKind.Password)
        {
            return new(ComposedText.MaskCharacter, composed.Length);
        }

        return string.Create(composed.Length, new ComposedSource(composed, kind == TextFieldKind.MultiLine), static (shown, source) =>
        {
            for (var i = 0; i < shown.Length; i++)
            {
                var character = source.Text[i];
                shown[i] = char.IsControl(character) && !(source.Lines && character == '\n') ? ' ' : character;
            }
        });
    }
}
