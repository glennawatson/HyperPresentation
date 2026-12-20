// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A character that was typed.</summary>
/// <param name="Character">The character.</param>
/// <param name="Held">The modifier keys held at the time.</param>
[DebuggerDisplay("TypedCharacter {Character} with {Held}")]
public readonly record struct TypedCharacter(Rune Character, KeyModifiers Held);
