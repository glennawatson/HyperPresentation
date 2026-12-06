// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>The lists of actions elements offer screen readers, made once and shared, so a reader's sync makes none.</summary>
internal static class ActionSets
{
    /// <summary>Gets the list of no actions.</summary>
    internal static string[] None { get; } = [];

    /// <summary>Gets the list of a click.</summary>
    internal static string[] Click { get; } = [AccessibleActions.Click];

    /// <summary>Gets the list of a toggle.</summary>
    internal static string[] Toggle { get; } = [AccessibleActions.Toggle];

    /// <summary>Gets the list of a choice.</summary>
    internal static string[] Select { get; } = [AccessibleActions.Select];

    /// <summary>Gets the list of opening.</summary>
    internal static string[] Expand { get; } = [AccessibleActions.Expand];

    /// <summary>Gets the list of closing.</summary>
    internal static string[] Collapse { get; } = [AccessibleActions.Collapse];
}
