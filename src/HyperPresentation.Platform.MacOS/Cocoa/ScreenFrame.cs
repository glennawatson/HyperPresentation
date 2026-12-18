// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>What is needed to turn the app's screen pixels, measured from the top left, into Cocoa's screen points, measured from the bottom left.</summary>
/// <param name="Scale">Device pixels per point.</param>
/// <param name="ScreenHeight">The height of the screen in points.</param>
[DebuggerDisplay("ScreenFrame scale {Scale}, height {ScreenHeight}")]
[SupportedOSPlatform("macos26.0")]
public readonly record struct ScreenFrame(double Scale, double ScreenHeight)
{
    /// <summary>Reads the scale and screen height of the window a view is in.</summary>
    /// <param name="view">The <c>NSView</c>.</param>
    /// <returns>The frame; a scale of 1 and no height when the view is in no window.</returns>
    public static ScreenFrame Of(ObjectiveCObject view)
    {
        var window = view.IsNone ? ObjectiveCObject.None : ObjectiveCMessages.Send(view, CocoaSelectors.Window);
        return window.IsNone
            ? new(1, 0)
            : new(Math.Max(1, ObjectiveCMessages.SendDouble(window, CocoaSelectors.BackingScaleFactor)), PrimaryHeight(0));
    }

    /// <summary>
    /// Gets the height of the primary display, the first of <c>NSScreen.screens</c>, whose bottom left corner is the origin of every
    /// screen coordinate; the height of the display a window is on would flip a window on a second display wrongly.
    /// </summary>
    /// <param name="whenNone">The height to give when there is no display.</param>
    /// <returns>The height in points.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double PrimaryHeight(double whenNone) =>
        HeightOf(ObjectiveCMessages.Send(ObjectiveCMessages.Send(CocoaFrameworks.Class("NSScreen"u8).AsObject, CocoaSelectors.Screens), CocoaSelectors.FirstObject), whenNone);

    /// <summary>Reads the height of a screen, for a window that may be on none, as a window off every screen is.</summary>
    /// <param name="screen">The <c>NSScreen</c>, or none.</param>
    /// <param name="whenNone">The height to use when there is no screen.</param>
    /// <returns>The height in points.</returns>
    public static double HeightOf(ObjectiveCObject screen, double whenNone) =>
        screen.IsNone ? whenNone : CocoaMessages.SendRect(screen, CocoaSelectors.Frame).Height;

    /// <summary>Turns bounds in screen pixels into a Cocoa rectangle in screen points.</summary>
    /// <param name="bounds">The bounds, measured from the top left of the screen.</param>
    /// <returns>The rectangle, measured from the bottom left of the screen.</returns>
    public CoreGraphicsRect ToCocoa(in AccessibleBounds bounds) => new(
        bounds.X / Scale,
        ScreenHeight - ((bounds.Y + bounds.Height) / Scale),
        bounds.Width / Scale,
        bounds.Height / Scale);
}
