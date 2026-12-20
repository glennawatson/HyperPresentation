// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Where the pointer is and what is pressed.</summary>
/// <param name="X">Device pixels from the left of the drawing area.</param>
/// <param name="Y">Device pixels from the top of the drawing area.</param>
/// <param name="Buttons">The button that went down or came up, or the buttons held for a move.</param>
/// <param name="Held">The modifier keys held at the time.</param>
[DebuggerDisplay("PointerInput ({X}, {Y}) {Buttons} with {Held}")]
public readonly record struct PointerInput(int X, int Y, PointerButtons Buttons, KeyModifiers Held);
