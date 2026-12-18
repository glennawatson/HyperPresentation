// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Where in a window's drawing area something was dropped, in device pixels from the area's top left, like a pointer event.</summary>
/// <param name="X">Pixels from the left of the drawing area.</param>
/// <param name="Y">Pixels from the top of the drawing area.</param>
[DebuggerDisplay("DropPosition ({X}, {Y})")]
public readonly record struct DropPosition(int X, int Y);
