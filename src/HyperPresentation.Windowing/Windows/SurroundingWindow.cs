// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>The part of a control's text an input method is given.</summary>
/// <param name="Text">The part.</param>
/// <param name="Start">Where the part starts in the whole text, in UTF-16 characters.</param>
/// <param name="Cursor">The cursor within the part.</param>
/// <param name="Anchor">The other end of the selection within the part.</param>
[DebuggerDisplay("SurroundingWindow {Cursor} of {Text.Length}")]
public readonly record struct SurroundingWindow(string Text, int Start, int Cursor, int Anchor);
