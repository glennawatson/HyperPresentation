// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>The rectangle of a text cursor in the window's drawing area, which an input method places its candidate window beside.</summary>
/// <param name="X">Pixels from the left of the drawing area.</param>
/// <param name="Y">Pixels from the top of the drawing area.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
[DebuggerDisplay("TextInputArea ({X}, {Y}, {Width}, {Height})")]
public readonly record struct TextInputArea(int X, int Y, int Width, int Height);
