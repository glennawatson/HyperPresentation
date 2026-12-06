// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The lines a multi-line field's text wraps to, kept until the text or the width changes.</summary>
[DebuggerDisplay("TextLines: {Count} lines at {Width}")]
internal sealed class TextLines
{
    /// <summary>Gets where each line starts in the text.</summary>
    internal List<int> Starts { get; } = [];

    /// <summary>Gets each line's text, without its line break.</summary>
    internal List<string> Texts { get; } = [];

    /// <summary>Gets or sets the text the lines were wrapped from.</summary>
    internal string Source { get; set; } = string.Empty;

    /// <summary>Gets or sets the width the lines were wrapped to, or -1 before the first wrap.</summary>
    internal double Width { get; set; } = -1;

    /// <summary>Gets the number of lines.</summary>
    internal int Count => Starts.Count;
}
