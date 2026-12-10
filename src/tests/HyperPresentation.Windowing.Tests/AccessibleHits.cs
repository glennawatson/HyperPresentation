// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Finds which node of a test accessibility tree a point falls on.</summary>
internal static class AccessibleHits
{
    /// <summary>Finds the last node whose bounds hold a point, so a node added after its parent wins.</summary>
    /// <param name="nodes">The nodes, in the order they were added.</param>
    /// <param name="x">The horizontal place.</param>
    /// <param name="y">The vertical place.</param>
    /// <returns>The node's id, or -1 when none holds the point.</returns>
    internal static int Last(Dictionary<int, AccessibleNode>.ValueCollection nodes, int x, int y)
    {
        var found = -1;
        foreach (var node in nodes)
        {
            var bounds = node.Bounds;
            if (x >= bounds.X && x < bounds.X + bounds.Width && y >= bounds.Y && y < bounds.Y + bounds.Height)
            {
                found = node.Id;
            }
        }

        return found;
    }
}
