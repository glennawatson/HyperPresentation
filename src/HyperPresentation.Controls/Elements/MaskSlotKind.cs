// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What one place of a text field's mask takes.</summary>
internal enum MaskSlotKind
{
    /// <summary>A character the mask writes itself, such as a dash or a bracket.</summary>
    Literal = 0,

    /// <summary>A digit the user must type: <c>0</c>.</summary>
    Digit = 1,

    /// <summary>A digit the user may type: <c>9</c>.</summary>
    OptionalDigit = 2,

    /// <summary>A letter the user must type: <c>L</c>.</summary>
    Letter = 3,

    /// <summary>A letter the user may type: <c>?</c>.</summary>
    OptionalLetter = 4,

    /// <summary>A letter or digit the user must type: <c>A</c>.</summary>
    LetterOrDigit = 5,

    /// <summary>A letter or digit the user may type: <c>a</c>.</summary>
    OptionalLetterOrDigit = 6,

    /// <summary>Any character the user must type: <c>&amp;</c>.</summary>
    Any = 7,

    /// <summary>Any character the user may type: <c>C</c>.</summary>
    OptionalAny = 8,
}
