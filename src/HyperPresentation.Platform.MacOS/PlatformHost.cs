// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperCodecs.Platform.Audio;
using HyperCodecs.Platform.Video;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Platform;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.Media;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform;

/// <summary>
/// What macOS gives an app: Cocoa windows, VideoToolbox media and the Application Support folder. Each platform project declares
/// this class with the same members, so an app head calls the one of the project it references.
/// </summary>
public static class PlatformHost
{
    /// <summary>Gets how the system's file names compare.</summary>
    public static StringComparison PathComparison => StringComparison.OrdinalIgnoreCase;

    /// <summary>
    /// Makes the platform ready to open windows. macOS has nothing to load, so the task is already complete; a head that also builds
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
    public static AppFolders FoldersFor(string applicationId) =>
        MacOSFolders.For(applicationId, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>Opens a native window with its screen reader bridge, which AppKit allows only on the process's main thread.</summary>
    /// <param name="applicationId">The app's id, which macOS takes from the app bundle instead.</param>
    /// <param name="preference">Which render backend to try first; the CPU is always the fallback.</param>
    /// <param name="logger">The logger platform problems are reported to.</param>
    /// <returns>The window and its bridge, which the caller owns.</returns>
    /// <exception cref="PlatformNotSupportedException">The process is not arm64 code.</exception>
    /// <remarks>Excluded from coverage: it needs the main thread of a process on a Mac.</remarks>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow OpenWindow(string applicationId, RenderBackendPreference preference, ILogger logger) => MacOSPlatform.Open(preference);

    /// <summary>Makes the system's video decoders, VideoToolbox, and its sound output, Audio Toolbox, through HyperCodecs.Platform.Mac.</summary>
    /// <returns>The media platform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMediaPlatform CreateMedia() => new SystemMediaPlatform(PlatformVideoDecoders.Create, PlatformAudioOutputs.Create);
}
