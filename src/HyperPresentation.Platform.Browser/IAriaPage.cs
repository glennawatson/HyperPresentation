// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The ARIA mirror of a canvas: elements a browser shows a screen reader in place of the picture, which it cannot read. The page
/// answers with real elements inside the canvas; a test answers with its own to see what a tree asked for.
/// </summary>
public interface IAriaPage : IDisposable
{
    /// <summary>Gives what to call when a screen reader uses an element.</summary>
    /// <param name="activated">Called with the element's number.</param>
    void Listen(Action<int> activated);

    /// <summary>Makes an element, or changes the one with the number.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="element">The role, name, text, description and attributes.</param>
    void SetElement(int id, in AriaElement element);

    /// <summary>Puts elements inside another, in order. An element with a parent that is not there yet waits outside the mirror.</summary>
    /// <param name="id">The parent's number.</param>
    /// <param name="children">The children's numbers, in order.</param>
    void SetChildren(int id, ReadOnlySpan<int> children);

    /// <summary>Makes an element the root of the mirror.</summary>
    /// <param name="id">The element's number.</param>
    void SetRoot(int id);

    /// <summary>Takes an element out of the mirror.</summary>
    /// <param name="id">The element's number.</param>
    void Remove(int id);

    /// <summary>Tells the screen reader which element has the keyboard focus.</summary>
    /// <param name="id">The element's number, or -1 when none has.</param>
    void SetFocus(int id);

    /// <summary>Has the screen reader speak some words.</summary>
    /// <param name="message">The words.</param>
    void Announce(string message);
}
