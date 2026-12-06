// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A clipboard that keeps its text in memory.</summary>
[DebuggerDisplay("MemoryClipboard: {Text}")]
internal sealed class MemoryClipboard : ITextClipboard
{
    /// <summary>Gets or sets the text on the clipboard.</summary>
    internal string? Text { get; set; }

    /// <inheritdoc/>
    public string? GetText() => Text;

    /// <inheritdoc/>
    public void SetText(string text) => Text = text;
}
