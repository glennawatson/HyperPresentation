// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a text field holds, which sets how it shows and edits its text.</summary>
public enum TextFieldKind
{
    /// <summary>Plain text.</summary>
    Text = 0,

    /// <summary>A secret: shown as dots, and never copied or cut to the clipboard.</summary>
    Password = 1,

    /// <summary>A search: a clear button shows while it holds text, and Escape clears it.</summary>
    Search = 2,

    /// <summary>
    /// Several lines that wrap to the field's width: Enter starts a new line and the field scrolls down its text. Control with Enter
    /// presses the default button of the dialog or panel the field is in.
    /// </summary>
    MultiLine = 3,
}
