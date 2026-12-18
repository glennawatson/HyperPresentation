// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The collapsible group of one category in the key binding editor.</summary>
/// <param name="Category">The category's name; empty for actions with none.</param>
/// <param name="Expander">The expander that holds the category's actions.</param>
[DebuggerDisplay("KeyBindingEditorGroup: {Category}")]
public sealed record KeyBindingEditorGroup(string Category, Expander Expander);
