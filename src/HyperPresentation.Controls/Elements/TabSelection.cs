// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Keeps the same tab selected as others come and go.</summary>
internal static class TabSelection
{
    /// <summary>Gets the index shift when another page moves across the selected one.</summary>
    /// <param name="selected">The selected index.</param>
    /// <param name="from">The moved page's previous index.</param>
    /// <param name="to">The moved page's new index.</param>
    /// <returns>The shift to keep the selected page open.</returns>
    internal static int ShiftSelection(int selected, int from, int to)
    {
        if (from < selected && to >= selected)
        {
            return -1;
        }

        return from > selected && to <= selected ? 1 : 0;
    }
}
