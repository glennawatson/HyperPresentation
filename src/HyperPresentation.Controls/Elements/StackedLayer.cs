// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>An open dialog or popup kept beneath another one, with the control the keyboard returns to when the upper one closes.</summary>
/// <param name="Root">The suspended dialog or popup.</param>
/// <param name="Focused">The control the keyboard was on inside it.</param>
[DebuggerDisplay("StackedLayer: {Root.Name}, keyboard on {Focused}")]
public readonly record struct StackedLayer(IElement Root, IElement? Focused);
