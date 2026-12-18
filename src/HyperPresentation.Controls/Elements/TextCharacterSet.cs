// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>A named set of the characters a text field takes.</summary>
public enum TextCharacterSet
{
    /// <summary>Every character.</summary>
    Any = 0,

    /// <summary>The digits 0 to 9.</summary>
    Digits = 1,

    /// <summary>Letters of any script, with the marks that join them, such as an accent written as its own character.</summary>
    Letters = 2,

    /// <summary>Letters of any script with their marks, and decimal digits of any script.</summary>
    LettersOrDigits = 3,

    /// <summary>The digits 0 to 9 and the letters A to F, in either case.</summary>
    Hexadecimal = 4,

    /// <summary>What a typed number is made of: decimal digits of any script, the signs <c>+</c> and <c>-</c>, <c>.</c>, <c>,</c>, an apostrophe and a space.</summary>
    DecimalNumber = 5,

    /// <summary>The space and the visible characters of a US keyboard, <c>U+0020</c> to <c>U+007E</c>.</summary>
    PrintableAscii = 6,
}
