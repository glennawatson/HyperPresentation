// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A key that went down or came up.</summary>
/// <param name="Key">The key.</param>
/// <param name="Held">The modifier keys held at the time.</param>
[DebuggerDisplay("KeyInput {Key} with {Held}")]
public readonly record struct KeyInput(Key Key, KeyModifiers Held);
