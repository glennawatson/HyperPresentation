// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What a kept width measures, with its text still in the caller's buffer, so a width is found without making a string.</summary>
/// <param name="text">The text.</param>
/// <param name="style">The style.</param>
[DebuggerDisplay("TextWidthSpanKey: {Text}")]
public readonly ref struct TextWidthSpanKey(ReadOnlySpan<char> text, TextStyle style)
{
    /// <summary>Gets the text.</summary>
    public ReadOnlySpan<char> Text { get; } = text;

    /// <summary>Gets the style.</summary>
    public TextStyle Style { get; } = style;
}
