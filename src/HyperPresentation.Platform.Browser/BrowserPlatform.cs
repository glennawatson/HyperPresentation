// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform.Browser;

/// <summary>Opens an app's window in a browser page.</summary>
public static partial class BrowserPlatform
{
    /// <summary>Loads the page's half of the platform. Await it once before the first window is opened.</summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>A task that completes when windows can be opened.</returns>
    /// <remarks>Excluded from coverage: it needs a browser page.</remarks>
    [ExcludeFromCodeCoverage]
    public static async Task LoadAsync(CancellationToken cancellationToken)
    {
        // The GPU device and the kept files are both waits on the browser, so they run together.
        var device = PageQuadDevice.LoadAsync(cancellationToken);
        await PageCanvas.ImportAsync(cancellationToken).ConfigureAwait(false);
        var kept = PageStorage.OpenAsync(cancellationToken);
        await device.ConfigureAwait(false);

        // The app's saved files are back in memory before it reads one. The page keeps the storage alive through what it calls.
        _ = BrowserStorage.Start(await kept.ConfigureAwait(false), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    /// <summary>Opens a window on the canvas element whose id is the app's id, or on a canvas made to fill the page when there is none.</summary>
    /// <param name="applicationId">The app's id, which is also the id of its canvas element.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger a fall back to the CPU is reported to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    /// <remarks>Excluded from coverage: it needs a browser page.</remarks>
    [ExcludeFromCodeCoverage]
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference, ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        return Open(PageCanvas.Attach(applicationId), preference, logger);
    }

    /// <summary>Opens a window on a canvas.</summary>
    /// <param name="canvas">The canvas, which the window now owns.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger a fall back to the CPU is reported to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    public static AccessibleWindow Open(IBrowserCanvas canvas, RenderBackendPreference preference, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(logger);
        var accessibility = new BrowserAccessibilityBridge(canvas.CreateAriaPage());
        try
        {
            var window = new BrowserWindow(canvas, RenderBackendChoices.Choose(preference), accessibility);
            if (window.FellBack)
            {
                FellBackToCpu(logger);
            }

            return new(window, accessibility);
        }
        catch
        {
            accessibility.Dispose();
            canvas.Dispose();
            throw;
        }
    }

    /// <summary>Reports that the browser gave the canvas no GPU.</summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 7401, Level = LogLevel.Warning, Message = "The browser gave the canvas no WebGL 2 context, so the window is drawn on the CPU.")]
    private static partial void FellBackToCpu(ILogger logger);
}
