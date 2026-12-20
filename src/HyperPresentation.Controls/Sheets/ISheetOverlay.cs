// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// What an app draws over its sheets and how it takes the pointer on them, such as a text selection, marks or links. The sheet view
/// keeps the scrolling, the zoom and the tiles; the overlay only works in sheet units through the places and points it is given.
/// </summary>
public interface ISheetOverlay
{
    /// <summary>Draws over one sheet in view once its tiles are down; an overlay that only takes input leaves it out. Runs on the UI thread in the frame, so it must not allocate.</summary>
    /// <param name="pass">The frame, clipped to the view.</param>
    /// <param name="place">Where the sheet is.</param>
    void Paint(IFramePass pass, in SheetPlace place)
    {
        // What an app marks through the view needs no drawing of its own.
    }

    /// <summary>Takes a button going down on the view, before the view pans with it.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="point">The point on the sheet under the pointer, or a point on no sheet.</param>
    /// <returns><see langword="true"/> when the overlay used it, so the view does not pan with it.</returns>
    bool PointerDown(in PointerInput pointer, in SheetPoint point) => false;

    /// <summary>Takes the pointer moving over the view, or anywhere after a press the overlay used.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="point">The point on the sheet under the pointer, or a point on no sheet.</param>
    /// <returns><see langword="true"/> when the overlay used it.</returns>
    bool PointerMoved(in PointerInput pointer, in SheetPoint point) => false;

    /// <summary>Takes the button of a press the overlay used coming up.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="point">The point on the sheet under the pointer, or a point on no sheet.</param>
    void PointerUp(in PointerInput pointer, in SheetPoint point)
    {
        // An overlay that uses no press has nothing to finish.
    }

    /// <summary>Hears that a press it used ended without the button coming up, so it lets go without acting on the press.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    void PointerCancelled(in PointerInput pointer)
    {
        // An overlay that uses no press has nothing to let go of.
    }

    /// <summary>Takes a key going down while the view has the keyboard, before the view scrolls with it.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the overlay used it, so the view does not scroll with it.</returns>
    bool KeyDown(in KeyInput key) => false;
}
