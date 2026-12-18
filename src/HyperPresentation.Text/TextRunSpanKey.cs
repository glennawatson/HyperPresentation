// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What a kept run of text shows, with its text still in the caller's buffer, so a run is found without making a string.</summary>
/// <param name="text">The text.</param>
/// <param name="style">The style.</param>
/// <param name="color">The colour as 0xAARRGGBB.</param>
[DebuggerDisplay("TextRunSpanKey: {Text}")]
public readonly ref struct TextRunSpanKey(ReadOnlySpan<char> text, TextStyle style, uint color)
{
    /// <summary>Gets the text.</summary>
    public ReadOnlySpan<char> Text { get; } = text;

    /// <summary>Gets the style.</summary>
    public TextStyle Style { get; } = style;

    /// <summary>Gets the colour as 0xAARRGGBB.</summary>
    public uint Color { get; } = color;
}
