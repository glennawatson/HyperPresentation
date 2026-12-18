// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Gives each part of the elements that expose parts a window-wide identifier, made when a reader first asks for it.</summary>
[DebuggerDisplay("AccessibleParts: {_ids.Count} elements")]
public sealed class AccessibleParts
{
    /// <summary>Protects the tables, which readers on other threads can reach.</summary>
    private readonly Lock _gate = new();

    /// <summary>The identifiers of each element's parts, in order.</summary>
    private readonly Dictionary<IElement, int[]> _ids = [];

    /// <summary>The element and place behind each identifier.</summary>
    private readonly Dictionary<int, PartAddress> _addresses = [];

    /// <summary>Forgets an element's parts.</summary>
    /// <param name="element">The element.</param>
    public void Forget(IElement element)
    {
        lock (_gate)
        {
            if (!_ids.Remove(element, out var ids))
            {
                return;
            }

            foreach (var id in ids)
            {
                _ = _addresses.Remove(id);
            }
        }
    }

    /// <summary>Forgets every element's parts.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _ids.Clear();
            _addresses.Clear();
        }
    }

    /// <summary>Gets the identifiers of an element's parts, making them the first time.</summary>
    /// <param name="tree">The tree that numbers elements.</param>
    /// <param name="element">The element.</param>
    /// <returns>The identifiers, in order.</returns>
    public int[] IdsOf(ElementAccessibility tree, IAccessibleParts element)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(element);
        lock (_gate)
        {
            var count = element.PartCount;
            if (_ids.TryGetValue(element, out var ids) && ids.Length == count)
            {
                return ids;
            }

            // Rows come and go; the ones that stay keep their numbers, so a reader does not lose its place.
            var old = ids ?? [];
            var next = new int[count];
            for (var i = 0; i < next.Length; i++)
            {
                if (i < old.Length)
                {
                    next[i] = old[i];
                    continue;
                }

                next[i] = tree.NextId();
                _addresses.Add(next[i], new(element, i));
            }

            for (var i = next.Length; i < old.Length; i++)
            {
                _ = _addresses.Remove(old[i]);
            }

            _ids[element] = next;
            return next;
        }
    }

    /// <summary>Gets the identifier of one part.</summary>
    /// <param name="tree">The tree that numbers elements.</param>
    /// <param name="element">The element.</param>
    /// <param name="index">The part.</param>
    /// <returns>The identifier, or -1 when there is no such part.</returns>
    public int IdOf(ElementAccessibility tree, IAccessibleParts element, int index)
    {
        var ids = IdsOf(tree, element);
        return (uint)index < (uint)ids.Length ? ids[index] : -1;
    }

    /// <summary>Finds the element and part behind an identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="address">Receives the address.</param>
    /// <returns>Whether the identifier is a part's.</returns>
    public bool TryAddress(int id, out PartAddress address)
    {
        lock (_gate)
        {
            return _addresses.TryGetValue(id, out address);
        }
    }
}
