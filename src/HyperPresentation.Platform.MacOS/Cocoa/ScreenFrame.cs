// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>What is needed to turn the app's screen pixels, measured from the top left, into Cocoa's screen points, measured from the bottom left.</summary>
/// <param name="Scale">Device pixels per point.</param>
/// <param name="ScreenHeight">The height of the screen in points.</param>
[DebuggerDisplay("ScreenFrame scale {Scale}, height {ScreenHeight}")]
internal readonly record struct ScreenFrame(double Scale, double ScreenHeight)
{
    /// <summary>Reads the scale and screen height of the window a view is in.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The frame; a scale of 1 and no height when the view is in no window.</returns>
    internal static ScreenFrame Of(nint view)
    {
        var window = NativeMethods.Send(view, NativeMethods.Selector("window"));
        if (window == 0)
        {
            return new(1, 0);
        }

        var screen = NativeMethods.Send(window, Selectors.Screen);
        var height = HeightOf(screen, 0);
        return new(Math.Max(1, NativeMethods.SendDouble(window, Selectors.BackingScaleFactor)), height);
    }

    /// <summary>Reads the height of a screen, for a window that may be on none, as a window off every screen is.</summary>
    /// <param name="screen">The NSScreen, or 0.</param>
    /// <param name="whenNone">The height to use when there is no screen.</param>
    /// <returns>The height in points.</returns>
    internal static double HeightOf(nint screen, double whenNone) => screen != 0 ? Cocoa.Rect(screen, Selectors.Frame).Height : whenNone;

    /// <summary>Turns bounds in screen pixels into a Cocoa rectangle in screen points.</summary>
    /// <param name="bounds">The bounds, measured from the top left of the screen.</param>
    /// <returns>The rectangle, measured from the bottom left of the screen.</returns>
    internal CocoaRect ToCocoa(in AccessibleBounds bounds) => new(
        bounds.X / Scale,
        ScreenHeight - ((bounds.Y + bounds.Height) / Scale),
        bounds.Width / Scale,
        bounds.Height / Scale);
}
