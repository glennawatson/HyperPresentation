// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The rules a text field puts the characters given to it through, read once each time one of them changes.</summary>
/// <param name="MaxLength">The most text elements the text holds; 0 or less for no limit.</param>
/// <param name="Casing">The case letters are given.</param>
/// <param name="Set">The named set a character must be in.</param>
/// <param name="Allowed">The characters a character must also be among, or <see langword="null"/> for any.</param>
[DebuggerDisplay("TextRules: max {MaxLength}, {Casing}, {Set}")]
public sealed record TextRules(int MaxLength, TextCasing Casing, TextCharacterSet Set, CharacterRanges? Allowed)
{
    /// <summary>Gets the rules of a field that has none.</summary>
    public static TextRules None { get; } = new(0, TextCasing.None, TextCharacterSet.Any, null);

    /// <summary>Gets a value indicating whether any rule is set.</summary>
    public bool IsActive => MaxLength > 0 || Casing != TextCasing.None || Set != TextCharacterSet.Any || Allowed is not null;
}
