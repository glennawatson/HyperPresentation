// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A turn of the wheel or a touchpad's scroll. One notch of a wheel is 1, and a touchpad gives parts of one.</summary>
/// <param name="Left">Notches to the left; a scroll to the right is negative.</param>
/// <param name="Up">Notches up; a scroll down is negative.</param>
/// <param name="Held">The modifier keys held at the time.</param>
[DebuggerDisplay("ScrollInput ({Left}, {Up}) with {Held}")]
public readonly record struct ScrollInput(double Left, double Up, KeyModifiers Held);
