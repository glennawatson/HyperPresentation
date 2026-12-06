// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The system clipboard as text fields use it: copy, cut and paste of plain text.</summary>
public interface ITextClipboard
{
    /// <summary>Gets the text on the clipboard.</summary>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds none.</returns>
    string? GetText();

    /// <summary>Puts text on the clipboard.</summary>
    /// <param name="text">The text.</param>
    void SetText(string text);
}
