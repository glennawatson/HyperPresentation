// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A <see cref="TextEditHandler"/>'s answer: accept the edit, refuse it, or put other text in its place.</summary>
/// <param name="Answer">What to do with the edit.</param>
/// <param name="Text">The text that goes where the edit's inserted text would have gone, for <see cref="TextEditAnswer.Replace"/>; ignored otherwise.</param>
[DebuggerDisplay("TextEditVerdict: {Answer}")]
public readonly record struct TextEditVerdict(TextEditAnswer Answer, string? Text)
{
    /// <summary>Gets the answer that lets the edit land as proposed; it is also what a default verdict means.</summary>
    public static TextEditVerdict Accept => default;

    /// <summary>Gets the answer that drops the edit.</summary>
    public static TextEditVerdict Refuse => new(TextEditAnswer.Refuse, null);

    /// <summary>Makes the answer that puts text where the edit's inserted text would have gone. The field's own rules still apply to it.</summary>
    /// <param name="text">The text; empty makes the edit a deletion.</param>
    /// <returns>The answer.</returns>
    public static TextEditVerdict Replace(string? text) => new(TextEditAnswer.Replace, text);
}
