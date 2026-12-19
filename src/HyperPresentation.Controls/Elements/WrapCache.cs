// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>The lines a plain text was last broken into, kept so a frame that draws the same text again breaks nothing and allocates nothing.</summary>
[DebuggerDisplay("WrapCache: {Wrapped.Lines.Length} lines, {Width} wide")]
internal sealed class WrapCache
{
    /// <summary>Gets or sets the text, or <see langword="null"/> before the first.</summary>
    internal string? Source { get; set; }

    /// <summary>Gets or sets the style it was measured in.</summary>
    internal TextStyle Style { get; set; }

    /// <summary>Gets or sets the width it was broken to.</summary>
    internal double Width { get; set; }

    /// <summary>Gets or sets the widest line's width.</summary>
    internal double Widest { get; set; }

    /// <summary>Gets or sets the lines.</summary>
    internal WrappedText Wrapped { get; set; } = new([], []);
}
