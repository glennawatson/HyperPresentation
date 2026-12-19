// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The last press of the main button on a sheet view, which tells a double click from two clicks.</summary>
/// <param name="At">When it was, as a timestamp of the host's time provider.</param>
/// <param name="X">The window point's x.</param>
/// <param name="Y">The window point's y.</param>
/// <param name="Repeats">The presses in the same place just before it.</param>
/// <param name="Held">The modifier keys held.</param>
[DebuggerDisplay("SheetPress: ({X}, {Y}) after {Repeats}")]
public readonly record struct SheetPress(long At, double X, double Y, int Repeats, KeyModifiers Held);
