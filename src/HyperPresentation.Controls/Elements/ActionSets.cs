// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>The lists of actions elements offer screen readers, made once and shared, so a reader's sync makes none.</summary>
public static class ActionSets
{
    /// <summary>Gets the list of no actions.</summary>
    public static string[] None { get; } = [];

    /// <summary>Gets the list of a click.</summary>
    public static string[] Click { get; } = [AccessibleActions.Click];

    /// <summary>Gets the list of a toggle.</summary>
    public static string[] Toggle { get; } = [AccessibleActions.Toggle];

    /// <summary>Gets the list of a choice.</summary>
    public static string[] Select { get; } = [AccessibleActions.Select];

    /// <summary>Gets the list of opening.</summary>
    public static string[] Expand { get; } = [AccessibleActions.Expand];

    /// <summary>Gets the list of closing.</summary>
    public static string[] Collapse { get; } = [AccessibleActions.Collapse];

    /// <summary>Gets the actions of a closed item that can also be chosen.</summary>
    public static string[] ExpandOrClick { get; } = [AccessibleActions.Expand, AccessibleActions.Click];

    /// <summary>Gets the actions of an open item that can also be chosen.</summary>
    public static string[] CollapseOrClick { get; } = [AccessibleActions.Collapse, AccessibleActions.Click];
}
