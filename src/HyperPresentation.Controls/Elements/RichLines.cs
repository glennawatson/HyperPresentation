// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Elements;

/// <summary>A <see cref="RichLabel"/>'s words placed on lines for one width, kept until its text or width changes.</summary>
[DebuggerDisplay("RichLines: {Count} lines at {Width}")]
public sealed class RichLines
{
    /// <summary>Gets the words in reading order.</summary>
    public List<RichPiece> Pieces { get; } = [];

    /// <summary>Gets or sets the marked text the words were placed from; <see langword="null"/> before they are placed.</summary>
    public string? Source { get; set; }

    /// <summary>Gets or sets the width the words were placed in; -1 before they are placed.</summary>
    public double Width { get; set; } = -1;

    /// <summary>Gets or sets how the text was set when the words were placed.</summary>
    public TextTypography Typography { get; set; }

    /// <summary>Gets or sets the window's body text size when the words were placed.</summary>
    public int TextSize { get; set; }

    /// <summary>Gets or sets the lines.</summary>
    public int Count { get; set; }

    /// <summary>Gets or sets the width of the widest line, without the spaces at its end.</summary>
    public double Widest { get; set; }
}
