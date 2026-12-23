// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>Finds the elements of a tree that a locator names.</summary>
public static class UiTreeSearch
{
    /// <summary>Fills <see cref="UiSearchScratch.Found"/> with the elements a locator names, in the order a reader meets them.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="locator">The locator.</param>
    /// <param name="scratch">The lists to fill.</param>
    public static void Find(IAccessibleTree tree, UiLocator locator, UiSearchScratch scratch)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(scratch);
        var found = scratch.Found;
        FindAll(tree, locator, scratch, found);
        Pick(found, locator.Index);
    }

    /// <summary>Determines whether an element is another or lies below it.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The number of the element asked about.</param>
    /// <param name="ancestor">The number of the element it may lie below.</param>
    /// <param name="scratch">The lists the walk uses.</param>
    /// <returns><see langword="true"/> when it is the element or lies below it.</returns>
    public static bool IsWithin(IAccessibleTree tree, int id, int ancestor, UiSearchScratch scratch)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(scratch);
        var visited = scratch.Visited;
        visited.Clear();

        // A tree whose parents loop back is walked once round and no further.
        for (var at = id; at >= 0 && visited.Add(at); at = tree.Get(at)?.ParentId ?? -1)
        {
            if (at == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps the one element a locator's index names, or every element when it names none.</summary>
    /// <param name="found">The elements found.</param>
    /// <param name="index">The index, <see cref="UiLocator.EveryMatch"/> or <see cref="UiLocator.LastMatch"/>.</param>
    internal static void Pick(List<AccessibleNode> found, int index)
    {
        if (index == UiLocator.EveryMatch)
        {
            return;
        }

        var place = index == UiLocator.LastMatch ? found.Count - 1 : index;
        if ((uint)place >= (uint)found.Count)
        {
            found.Clear();
            return;
        }

        var kept = found[place];
        found.Clear();
        found.Add(kept);
    }

    /// <summary>Fills a list with the elements a locator names.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="locator">The locator.</param>
    /// <param name="scratch">The lists the walk uses.</param>
    /// <param name="found">The list to fill.</param>
    private static void FindAll(IAccessibleTree tree, UiLocator locator, UiSearchScratch scratch, List<AccessibleNode> found)
    {
        found.Clear();
        scratch.Visited.Clear();
        if (locator.Scope is not { } scope)
        {
            scratch.Pending.Push(tree.RootId);
            Walk(tree, locator.Query, scratch, found);
            return;
        }

        // Each level of a chain keeps its own elements while the level below is searched.
        var scopes = new List<AccessibleNode>();
        FindAll(tree, scope, scratch, scopes);
        Pick(scopes, scope.Index);
        scratch.Visited.Clear();
        foreach (var node in scopes)
        {
            // An element under two of the scopes is found once: the walk reads no element twice.
            for (var i = node.Children.Length - 1; i >= 0; i--)
            {
                scratch.Pending.Push(node.Children[i]);
            }

            Walk(tree, locator.Query, scratch, found);
        }
    }

    /// <summary>Reads the elements waiting and everything below them, keeping those a query finds.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="query">The query.</param>
    /// <param name="scratch">The lists the walk uses.</param>
    /// <param name="found">The list the matches join.</param>
    private static void Walk(IAccessibleTree tree, UiQuery query, UiSearchScratch scratch, List<AccessibleNode> found)
    {
        var pending = scratch.Pending;
        while (pending.TryPop(out var id))
        {
            if (!scratch.Visited.Add(id) || tree.Get(id) is not { } node)
            {
                continue;
            }

            if (query.Matches(node))
            {
                found.Add(node);
            }

            for (var i = node.Children.Length - 1; i >= 0; i--)
            {
                pending.Push(node.Children[i]);
            }
        }
    }
}
