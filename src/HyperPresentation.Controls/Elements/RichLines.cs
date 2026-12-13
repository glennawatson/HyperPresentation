// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A <see cref="RichLabel"/>'s words placed on lines for one width, kept until its text or width changes.</summary>
[DebuggerDisplay("RichLines: {Count} lines at {Width}")]
internal sealed class RichLines
{
    /// <summary>Gets the words in reading order.</summary>
    internal List<RichPiece> Pieces { get; } = [];

    /// <summary>Gets or sets the marked text the words were placed from; <see langword="null"/> before they are placed.</summary>
    internal string? Source { get; set; }

    /// <summary>Gets or sets the width the words were placed in; -1 before they are placed.</summary>
    internal double Width { get; set; } = -1;

    /// <summary>Gets or sets the lines.</summary>
    internal int Count { get; set; }

    /// <summary>Gets or sets the width of the widest line, without the spaces at its end.</summary>
    internal double Widest { get; set; }
}
