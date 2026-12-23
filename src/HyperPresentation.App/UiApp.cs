// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.App;

/// <summary>
/// Runs a tree of elements in a native window, drawn on the GPU with the CPU as the fallback, and published to the platform's screen
/// readers. The app head opens the window with the <c>PlatformHost</c> of the platform project it references.
/// </summary>
public static class UiApp
{
    /// <summary>Runs a tree of elements in a platform window, closing the window when the tree is refused.</summary>
    /// <param name="opened">The platform window and its screen reader bridge, which this now owns.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <returns>The running window.</returns>
    public static UiWindow Attach(AccessibleWindow opened, IElement content, UiWindowOptions options)
    {
        try
        {
            return UiWindow.Attach(opened.Window, content, options, opened);
        }
        catch
        {
            opened.Dispose();
            throw;
        }
    }

    /// <summary>Reads a window's events until it closes, then disposes it.</summary>
    /// <param name="window">The window, which this now owns.</param>
    public static void RunUntilClosed(UiWindow window)
    {
        using (window)
        {
            window.Run();
        }
    }

    /// <summary>
    /// Reads a window's events until it closes, then disposes it, on every system: a browser page, which cannot hold its thread, is
    /// followed as <see cref="UiWindow.RunAsync"/> follows it.
    /// </summary>
    /// <param name="window">The window, which this now owns.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    /// <returns>A task that completes when the window has closed and is disposed.</returns>
    public static async Task RunUntilClosedAsync(UiWindow window, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        using (window)
        {
            await window.RunAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
