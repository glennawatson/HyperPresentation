// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The names of the scopes the toolkit itself uses.</summary>
public static class KeyScopes
{
    /// <summary>Gets the scope of the controls' own commands, such as moving down a list. A rebound key is turned into the control's own key before any control sees it.</summary>
    public static string Controls { get; } = "controls";

    /// <summary>Gets the scope host actions are in unless the host names another.</summary>
    public static string App { get; } = "app";
}
