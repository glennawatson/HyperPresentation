// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Text an input method selected in <see cref="TextInputState.SurroundingText"/>, which what it types next replaces.</summary>
/// <param name="Start">The first UTF-16 character.</param>
/// <param name="End">The character after the last.</param>
[DebuggerDisplay("SurroundingSelection {Start} to {End}")]
public readonly record struct SurroundingSelection(int Start, int End);
