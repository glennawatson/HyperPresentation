// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.App.State;

/// <summary>
/// How a window was left. Its place on screen is not kept: a window cannot be moved through <see cref="IPlatformWindow"/>, and Wayland
/// lets no app place its own.
/// </summary>
/// <param name="Width">The width when not maximized, in device independent pixels, or 0 when not known.</param>
/// <param name="Height">The height when not maximized, in device independent pixels, or 0 when not known.</param>
/// <param name="Maximized">Whether it was maximized.</param>
[DebuggerDisplay("WindowPlacement: {Width}x{Height}")]
public sealed record WindowPlacement(int Width, int Height, bool Maximized)
{
    /// <summary>Gets the placement of a window nothing is known of.</summary>
    public static WindowPlacement Unknown { get; } = new(0, 0, false);

    /// <summary>Gets how a window is now. A maximized or full screen window keeps the size it had before.</summary>
    /// <param name="window">The window.</param>
    /// <param name="before">The placement it had.</param>
    /// <returns>The placement.</returns>
    public static WindowPlacement Of(IPlatformWindow window, WindowPlacement before)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(before);
        if (window.IsMaximized || window.IsFullScreen)
        {
            return before with { Maximized = window.IsMaximized || before.Maximized };
        }

        var size = window.ClientSize;
        var scale = window.Scale > 0 ? window.Scale : 1;
        return size is { Width: > 0, Height: > 0 }
            ? new((int)Math.Round(size.Width / scale), (int)Math.Round(size.Height / scale), false)
            : before with { Maximized = false };
    }

    /// <summary>Puts a window as it was left, where the system lets an app size its window.</summary>
    /// <param name="window">The window.</param>
    public void Restore(IPlatformWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var scale = window.Scale > 0 ? window.Scale : 1;
        if (Width > 0 && Height > 0)
        {
            window.SetSize((int)Math.Round(Width * scale), (int)Math.Round(Height * scale));
        }

        if (Maximized)
        {
            window.SetMaximized(true);
        }
    }
}
