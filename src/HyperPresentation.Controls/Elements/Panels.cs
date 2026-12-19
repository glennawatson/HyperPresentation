// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Animation;

namespace HyperPresentation.Controls.Elements;

/// <summary>Adds, removes, moves and disposes the children of a panel.</summary>
public static class Panels
{
    /// <summary>Adds a child at the end of a panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child, which must not be in another panel or tree.</param>
    /// <exception cref="InvalidOperationException">The child is already in a panel or a tree.</exception>
    public static void Add(IPanel panel, IElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        var state = child.ElementState;
        if (state.Parent is not null || state.Host is not null)
        {
            throw new InvalidOperationException("The element is already in a tree.");
        }

        state.Parent = panel;
        panel.PanelState.Children.Add(child);
        ElementChanges.Owner(panel)?.Reader?.AttachBranch(child, true);
        ElementChanges.Invalidate(panel, true);
        ScreenIcons.OpenAdded(panel, child);
        StoryboardRuns.Joined(child);
        ShownFocus.Follow(child);
    }

    /// <summary>Takes a child out of a panel without disposing it. The icons of the screens in the child are let go, and loaded again if it is added again.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it was a child of the panel.</returns>
    public static bool Remove(IPanel panel, IElement? child)
    {
        if (child is null || !panel.PanelState.Children.Remove(child))
        {
            return false;
        }

        child.ElementState.Parent = null;
        ScreenIcons.Release(child);
        ElementChanges.Owner(panel)?.ForgetBranch(child);
        ElementChanges.Invalidate(panel, true);
        return true;
    }

    /// <summary>
    /// Puts an element in the place of another in a panel, for the setter of a control's property that holds one element. The element
    /// taken out is not disposed. With none before, the element goes at the end.
    /// </summary>
    /// <typeparam name="TElement">The type of element the property holds.</typeparam>
    /// <param name="panel">The panel.</param>
    /// <param name="held">The element held now, which becomes <paramref name="next"/>.</param>
    /// <param name="next">The element to hold, or <see langword="null"/> for none.</param>
    /// <exception cref="InvalidOperationException">The element to hold is already in a panel or a tree; nothing has changed.</exception>
    public static void Swap<TElement>(IPanel panel, ref TElement? held, TElement? next)
        where TElement : class, IElement
    {
        ArgumentNullException.ThrowIfNull(panel);
        if (ReferenceEquals(held, next))
        {
            return;
        }

        var place = held is null ? panel.PanelState.Children.Count : panel.PanelState.Children.IndexOf(held);
        if (next is not null)
        {
            Add(panel, next);
        }

        _ = Remove(panel, held);
        held = next;
        if (next is not null)
        {
            MoveChild(panel, next, place);
        }
    }

    /// <summary>Checks whether a panel owns a child, not just its popup placement.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The element.</param>
    /// <returns>Whether it is in the child list.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ContainsChild(IPanel panel, IElement child) => panel.PanelState.Children.Contains(child);

    /// <summary>Moves a child to a new place among the others, keeping the others' order.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <param name="index">Its new place.</param>
    public static void MoveChild(IPanel panel, IElement child, int index)
    {
        var children = panel.PanelState.Children;
        if (!children.Remove(child))
        {
            return;
        }

        children.Insert(Math.Clamp(index, 0, children.Count), child);
    }

    /// <summary>Disposes every child of a panel.</summary>
    /// <param name="panel">The panel.</param>
    public static void DisposeChildren(IPanel panel)
    {
        var children = panel.PanelState.Children;
        for (var i = 0; i < children.Count; i++)
        {
            children[i].Dispose();
        }
    }
}
