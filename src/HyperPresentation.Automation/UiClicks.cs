// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Automation;

/// <summary>How an element is clicked.</summary>
/// <param name="Button">The button.</param>
/// <param name="Held">The modifier keys held.</param>
/// <param name="Count">How many times, with no pause between: 2 for a double click.</param>
[DebuggerDisplay("UiClicks: {Button} x{Count}, {Held}")]
public readonly record struct UiClicks(PointerButtons Button, KeyModifiers Held, int Count);
