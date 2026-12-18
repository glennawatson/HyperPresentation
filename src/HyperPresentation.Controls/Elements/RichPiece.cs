// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A word of a <see cref="RichLabel"/> placed on a line, with the spaces after it.</summary>
/// <param name="Text">The word and the spaces after it.</param>
/// <param name="Run">The run it comes from.</param>
/// <param name="X">Where it starts, from the label's left edge.</param>
/// <param name="Line">The line it is on, from 0.</param>
/// <param name="InkWidth">The width of the word without the spaces after it, which a link underlines and a click lands on.</param>
/// <param name="Start">Where the word starts in the label's text without marks, which highlights are counted in.</param>
[DebuggerDisplay("RichPiece: {Text} on line {Line}")]
public readonly record struct RichPiece(string Text, int Run, double X, int Line, double InkWidth, int Start);
