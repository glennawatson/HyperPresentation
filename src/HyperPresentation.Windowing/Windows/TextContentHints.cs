// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>How an input method should treat the text of a focused control. The values are those of the Wayland protocol.</summary>
[Flags]
public enum TextContentHints
{
    /// <summary>No hint.</summary>
    None = 0,

    /// <summary>Words may be completed.</summary>
    Completion = 1 << 0,

    /// <summary>Spelling may be checked.</summary>
    Spellcheck = 1 << 1,

    /// <summary>Sentences may be capitalised.</summary>
    AutoCapitalization = 1 << 2,

    /// <summary>Lower case is preferred.</summary>
    Lowercase = 1 << 3,

    /// <summary>Upper case is preferred.</summary>
    Uppercase = 1 << 4,

    /// <summary>Capitalised words are preferred.</summary>
    Titlecase = 1 << 5,

    /// <summary>The characters are not shown.</summary>
    HiddenText = 1 << 6,

    /// <summary>The text must not be stored or learnt from.</summary>
    SensitiveData = 1 << 7,

    /// <summary>Latin characters are preferred.</summary>
    Latin = 1 << 8,

    /// <summary>The text has several lines.</summary>
    Multiline = 1 << 9,
}
