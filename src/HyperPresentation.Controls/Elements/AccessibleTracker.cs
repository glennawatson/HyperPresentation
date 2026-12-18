// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Keeps what screen readers have been told about each element and which elements have changed since, so a frame tells them
/// only what differs. Nothing is kept for an element no reader has asked about, so a window nobody reads costs nothing.
/// </summary>
[DebuggerDisplay("AccessibleTracker: {_told.Count} told")]
public sealed class AccessibleTracker
{
    /// <summary>Guards the tables: readers ask from their own threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The last node told for each number.</summary>
    private readonly Dictionary<int, AccessibleNode> _told = [];

    /// <summary>The numbers of the elements to compare at the next frame.</summary>
    private readonly HashSet<int> _touched = [];

    /// <summary>The numbers being compared, swapped with the touched ones so comparing allocates no list.</summary>
    private readonly List<int> _comparing = [];

    /// <summary>Records a node a reader has just been given.</summary>
    /// <param name="node">The node.</param>
    public void Record(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        lock (_gate)
        {
            _told[node.Id] = node;
        }
    }

    /// <summary>Gets the node last told for a number.</summary>
    /// <param name="id">The number.</param>
    /// <returns>The node, or <see langword="null"/> when no reader has asked about it.</returns>
    public AccessibleNode? Told(int id)
    {
        lock (_gate)
        {
            return _told.GetValueOrDefault(id);
        }
    }

    /// <summary>Marks an element to be compared at the next frame, when a reader knows it.</summary>
    /// <param name="id">The element's number.</param>
    public void Touch(int id)
    {
        lock (_gate)
        {
            if (_told.ContainsKey(id))
            {
                _ = _touched.Add(id);
            }
        }
    }

    /// <summary>Forgets an element that has left the window.</summary>
    /// <param name="id">The element's number.</param>
    public void Forget(int id)
    {
        lock (_gate)
        {
            _ = _told.Remove(id);
            _ = _touched.Remove(id);
        }
    }

    /// <summary>Forgets everything.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _told.Clear();
            _touched.Clear();
            _comparing.Clear();
        }
    }

    /// <summary>Takes the elements touched since the last call. Only the thread that draws the window calls it.</summary>
    /// <returns>Their numbers, valid until the next call.</returns>
    public List<int> TakeTouched()
    {
        _comparing.Clear();
        lock (_gate)
        {
            foreach (var id in _touched)
            {
                _comparing.Add(id);
            }

            _touched.Clear();
        }

        return _comparing;
    }
}
