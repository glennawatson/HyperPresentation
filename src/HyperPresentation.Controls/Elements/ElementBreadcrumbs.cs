// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>Lights, presses and keys a <see cref="Breadcrumb"/>.</summary>
public static class ElementBreadcrumbs
{
    /// <summary>Goes back to the place under a press.</summary>
    /// <param name="host">The host.</param>
    /// <param name="crumbs">The trail.</param>
    /// <param name="x">The press's x.</param>
    public static void Press(ElementHost host, Breadcrumb crumbs, double x)
    {
        var index = BreadcrumbPainter.CrumbAt(host.Look, crumbs.Bounds, crumbs.Items, x);
        if (index < 0)
        {
            return;
        }

        crumbs.FocusCrumb = index;
        crumbs.Activate(index);
    }

    /// <summary>Lights the place under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="crumbs">The trail.</param>
    /// <param name="x">The pointer's x.</param>
    /// <returns><see langword="true"/> when the lit place changed.</returns>
    public static bool Hover(ElementHost host, Breadcrumb crumbs, double x)
    {
        var index = BreadcrumbPainter.CrumbAt(host.Look, crumbs.Bounds, crumbs.Items, x);
        index = index < crumbs.Items.Count - 1 ? index : -1;
        if (index == crumbs.HoverCrumb)
        {
            return false;
        }

        crumbs.HoverCrumb = index;
        crumbs.Invalidate(false);
        return true;
    }

    /// <summary>Lets a trail use a key: Left and Right move between the places that are links, Home and End to the ends, Enter and Space go.</summary>
    /// <param name="crumbs">The trail.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(Breadcrumb crumbs, Key key)
    {
        var last = crumbs.Items.Count - Breadcrumb.LastLinkBack;
        if (last < 0)
        {
            return false;
        }

        if (key is Core.Input.Key.Enter or Core.Input.Key.Space)
        {
            crumbs.Activate(crumbs.FocusCrumb);
            return true;
        }

        int? next = key switch
        {
            Core.Input.Key.Left => crumbs.FocusCrumb - 1,
            Core.Input.Key.Right => crumbs.FocusCrumb + 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => last,
            _ => null,
        };

        if (next is not { } moved)
        {
            return false;
        }

        crumbs.FocusCrumb = Math.Clamp(moved, 0, last);
        crumbs.Invalidate(false);
        return true;
    }
}
