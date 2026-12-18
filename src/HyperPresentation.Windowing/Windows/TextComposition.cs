// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Text an input method is still building, shown in the text box before the user commits it. The committed text arrives as a typed text event.</summary>
/// <param name="Text">The text being composed, empty when the composition ended.</param>
/// <param name="CursorStart">The index in <paramref name="Text"/> where the input method's cursor starts, or -1 when it shows none.</param>
/// <param name="CursorEnd">The index in <paramref name="Text"/> where the input method's cursor ends, or -1 when it shows none.</param>
[DebuggerDisplay("TextComposition \"{Text}\" ({CursorStart}, {CursorEnd})")]
public sealed record TextComposition(string Text, int CursorStart, int CursorEnd);
