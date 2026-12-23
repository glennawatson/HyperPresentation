// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Platform;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform;

/// <summary>
/// What Linux gives an app: Wayland or X11 windows, VA-API and PulseAudio or PipeWire media, and XDG folders. Each platform project
/// declares this class with the same members, so an app head calls the one of the project it references.
/// </summary>
public static class PlatformHost
{
    /// <summary>Gets how the system's file names compare.</summary>
    public static StringComparison PathComparison => StringComparison.Ordinal;

    /// <summary>
    /// Makes the platform ready to open windows. Linux has nothing to load, so the task is already complete; a head that also builds
    /// for the browser, which loads its page code here, awaits it on every system.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A completed task, or a cancelled one when the token already is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Task PrepareAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

    /// <summary>Finds the folders an app's saved state goes in. Nothing is made until something is saved.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <returns>The folders.</returns>
    /// <exception cref="ArgumentException">The id is blank, names a parent folder or holds a path separator.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AppFolders FoldersFor(string applicationId) => LinuxFolders.For(
        applicationId,
        Environment.GetEnvironmentVariable,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>Opens a native window with its screen reader bridge.</summary>
    /// <param name="applicationId">The app's id: the name of its .desktop file without the extension.</param>
    /// <param name="preference">Which render backend to try first; the CPU is always the fallback.</param>
    /// <param name="logger">The logger platform problems are reported to.</param>
    /// <returns>The window and its bridge, which the caller owns.</returns>
    /// <remarks>Excluded from coverage: it needs a Wayland compositor or an X server.</remarks>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow OpenWindow(string applicationId, RenderBackendPreference preference, ILogger logger) =>
        LinuxPlatform.Open(applicationId, preference, logger);

    /// <summary>Makes the system's video decoders and sound output.</summary>
    /// <returns>The media platform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMediaPlatform CreateMedia() => new LinuxMediaPlatform();
}
