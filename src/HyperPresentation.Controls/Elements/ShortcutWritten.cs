// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>What a menu item's written shortcut label was made for.</summary>
/// <param name="Key">The key.</param>
/// <param name="Modifiers">The modifiers.</param>
/// <param name="Symbols">Whether it was written with symbols.</param>
[DebuggerDisplay("ShortcutWritten {Modifiers}+{Key}")]
internal readonly record struct ShortcutWritten(Key Key, KeyModifiers Modifiers, bool Symbols);
