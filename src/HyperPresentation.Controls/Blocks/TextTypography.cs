// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Blocks;

/// <summary>How reading text is set: the face and size, the space between lines and paragraphs, how wide a line may be, and the colours.</summary>
/// <param name="Family">The kind of face.</param>
/// <param name="Size">The text size, in the unit of the window's body text; 0 or less uses the body size.</param>
/// <param name="LineSpacing">The distance from one line to the next as a multiple of the text's own line height; below 1 is taken as 1.</param>
/// <param name="ParagraphSpacing">The space after a block as a multiple of the line height; below 0 is taken as 0.</param>
/// <param name="MaxLineChars">The most characters a line may hold, which keeps lines easy to follow on a wide window; 0 or less for the whole width.</param>
/// <param name="Paper">The background colour as 0xAARRGGBB, or 0 for the window's own.</param>
/// <param name="Ink">The text colour as 0xAARRGGBB, or 0 for the window's own.</param>
[DebuggerDisplay("TextTypography: {Family} {Size} px, lines {LineSpacing}, paragraphs {ParagraphSpacing}, {MaxLineChars} characters")]
public readonly record struct TextTypography(TextFamily Family, double Size, double LineSpacing, double ParagraphSpacing, int MaxLineChars, uint Paper, uint Ink)
{
    /// <summary>The default distance from one line to the next.</summary>
    private const double LineSpacingDefault = 1.4;

    /// <summary>The default space after a block.</summary>
    private const double ParagraphSpacingDefault = 0.6;

    /// <summary>The biggest text size, and the most a spacing may be, that are used; a bigger one is taken as this.</summary>
    private const double Biggest = 512;

    /// <summary>Gets the typography of the window's own text: its size and colours, with room between lines and paragraphs.</summary>
    public static TextTypography Default { get; } = new(TextFamily.Sans, 0, LineSpacingDefault, ParagraphSpacingDefault, 0, 0, 0);

    /// <summary>Gets the default distance from one line to the next, as a multiple of the line height.</summary>
    public static double DefaultLineSpacing => LineSpacingDefault;

    /// <summary>Gets the default space after a block, as a multiple of the line height.</summary>
    public static double DefaultParagraphSpacing => ParagraphSpacingDefault;

    /// <summary>Puts a size or a spacing in the range the typesetter works in: not a number becomes a fallback, and anything else is kept between 0 and a very large value.</summary>
    /// <param name="value">The value, which may be any number, however a typography was made.</param>
    /// <param name="low">The least the value may be.</param>
    /// <param name="fallback">What a value that is not a number becomes.</param>
    /// <returns>The value in range.</returns>
    public static double Bounded(double value, double low, double fallback) => double.IsNaN(value) ? fallback : Math.Clamp(value, low, Biggest);

    /// <summary>Gets the typography with a text size; one that is not a number, or below 0, becomes 0, the window's own size, and a huge one is cut.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The typography.</returns>
    public TextTypography WithSize(double size) => this with { Size = Bounded(size, 0, 0) };

    /// <summary>Gets the typography with a distance from one line to the next; one below 1 becomes 1, so lines never overlap.</summary>
    /// <param name="spacing">The distance as a multiple of the line height.</param>
    /// <param name="fallback">What to use when the distance is not a number.</param>
    /// <returns>The typography.</returns>
    public TextTypography WithLineSpacing(double spacing, double fallback) => this with { LineSpacing = Bounded(spacing, 1, fallback) };

    /// <summary>Gets the typography with the space after a block.</summary>
    /// <param name="spacing">The space as a multiple of the line height.</param>
    /// <returns>The typography.</returns>
    public TextTypography WithParagraphSpacing(double spacing) => this with { ParagraphSpacing = Bounded(spacing, 0, ParagraphSpacingDefault) };

    /// <summary>Gets the typography with the most characters a line may hold; below 0 becomes 0, the whole width.</summary>
    /// <param name="chars">The most characters.</param>
    /// <returns>The typography.</returns>
    public TextTypography WithMaxLineChars(int chars) => this with { MaxLineChars = Math.Max(0, chars) };
}
