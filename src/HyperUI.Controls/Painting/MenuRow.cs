// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperUI.Controls.Painting;

/// <summary>What one row of a menu shows.</summary>
/// <param name="Text">The label.</param>
/// <param name="Shortcut">The keys that do the same, shown against the row's end; empty for none.</param>
/// <param name="Checkable">Whether the row is an option that is on or off, which leaves room for a tick.</param>
/// <param name="Submenu">Whether the row opens another menu, which shows an arrow at its end.</param>
[DebuggerDisplay("MenuRow: {Text}")]
public readonly record struct MenuRow(string Text, string Shortcut, bool Checkable, bool Submenu);
