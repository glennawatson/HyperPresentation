// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// What a walk of the tree in keyboard order found around the element the keyboard is on. The host keeps one and starts it
/// afresh for each walk, so moving the keyboard allocates nothing.
/// </summary>
internal sealed class FocusWalk
{
    /// <summary>Gets the element the keyboard is on.</summary>
    internal IElement? Current { get; private set; }

    /// <summary>Gets or sets a value indicating whether the walk has passed the current element.</summary>
    internal bool Passed { get; set; }

    /// <summary>Gets or sets the first element that takes the keyboard.</summary>
    internal IElement? First { get; set; }

    /// <summary>Gets or sets the last element that takes the keyboard.</summary>
    internal IElement? Last { get; set; }

    /// <summary>Gets or sets the last element that takes the keyboard before the current one.</summary>
    internal IElement? Before { get; set; }

    /// <summary>Gets or sets the first element that takes the keyboard after the current one.</summary>
    internal IElement? After { get; set; }

    /// <summary>Starts a new walk.</summary>
    /// <param name="current">The element the keyboard is on, or <see langword="null"/>.</param>
    /// <returns>This walk, emptied.</returns>
    internal FocusWalk Start(IElement? current)
    {
        Current = current;
        Passed = false;
        First = null;
        Last = null;
        Before = null;
        After = null;
        return this;
    }
}
