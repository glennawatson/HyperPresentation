// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Platform;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform;

/// <summary>
/// What a browser gives an app: a canvas of the page as its window, the managed media decoders with the page's sound, and folders in the page's own file
/// system. Each platform project declares this class with the same members, so an app head calls the one of the project it references.
/// </summary>
public static class PlatformHost
{
    /// <summary>Gets how the system's file names compare.</summary>
    public static StringComparison PathComparison => StringComparison.Ordinal;

    /// <summary>Makes the platform ready to open windows, by loading the page's half of it. Await it before <see cref="OpenWindow"/>.</summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>A task that completes when windows can be opened.</returns>
    /// <remarks>Excluded from coverage: it needs a browser page.</remarks>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Task PrepareAsync(CancellationToken cancellationToken) => BrowserPlatform.LoadAsync(cancellationToken);

    /// <summary>Finds the folders an app's saved state goes in. Nothing is made until something is saved.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <returns>The folders.</returns>
    /// <exception cref="ArgumentException">The id is blank, names a parent folder or holds a path separator.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AppFolders FoldersFor(string applicationId) =>
        BrowserFolders.For(applicationId, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>Opens the page's canvas as a window, with its screen reader bridge.</summary>
    /// <param name="applicationId">The app's id, which is also the id of its canvas element. A page with no such canvas gets one that fills it.</param>
    /// <param name="preference">Which render backend to try first; the CPU is always the fallback.</param>
    /// <param name="logger">The logger platform problems are reported to.</param>
    /// <returns>The window and its bridge, which the caller owns.</returns>
    /// <remarks>Excluded from coverage: it needs a browser page.</remarks>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow OpenWindow(string applicationId, RenderBackendPreference preference, ILogger logger) =>
        BrowserPlatform.Open(applicationId, preference, logger);

    /// <summary>Makes the media decoders, which in a browser are the managed ones, and the page's sound.</summary>
    /// <returns>The media platform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMediaPlatform CreateMedia() => new BrowserMediaPlatform(PageSound.Open, PageVideo.Open, TimeProvider.System);
}
