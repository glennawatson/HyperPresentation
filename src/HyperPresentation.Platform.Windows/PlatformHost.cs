// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperCodecs;
using HyperCodecs.Platform.Audio;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Platform;
using HyperPresentation.Platform.Media;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Platform;

/// <summary>
/// What Windows gives an app: Win32 windows, Media Foundation and WASAPI media, and the application data folders. Each platform
/// project declares this class with the same members, so an app head calls the one of the project it references.
/// </summary>
public static class PlatformHost
{
    /// <summary>Gets how the system's file names compare.</summary>
    public static StringComparison PathComparison => StringComparison.OrdinalIgnoreCase;

    /// <summary>
    /// Makes the platform ready to open windows. Windows has nothing to load, so the task is already complete; a head that also builds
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
    public static AppFolders FoldersFor(string applicationId) => WindowsFolders.For(
        applicationId,
        Environment.GetEnvironmentVariable,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>Opens a native window with its screen reader bridge.</summary>
    /// <param name="applicationId">The app's id, which Windows does not take for a window.</param>
    /// <param name="preference">Which render backend to try first; the CPU is always the fallback.</param>
    /// <param name="logger">The logger platform problems are reported to.</param>
    /// <returns>The window and its bridge, which the caller owns.</returns>
    /// <remarks>Excluded from coverage: it needs a Windows desktop.</remarks>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow OpenWindow(string applicationId, RenderBackendPreference preference, ILogger logger) => WindowsPlatform.Open(preference, logger);

    /// <summary>
    /// Makes the media platform of a build for plain .NET, which has the managed decoders and no sound: HyperCodecs.Platform.Windows has
    /// Media Foundation and WASAPI only for a Windows target framework, which this library is not built for.
    /// </summary>
    /// <returns>The media platform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMediaPlatform CreateMedia() => new SystemMediaPlatform();

    /// <summary>
    /// Makes the media platform over Windows's own decoders and sound output, which an app built for a Windows target framework such as
    /// <c>net11.0-windows10.0.19041</c> gets from HyperCodecs.Platform.Windows: <c>PlatformVideoDecoders.Create</c> and <c>PlatformAudioOutputs.Create</c>.
    /// </summary>
    /// <param name="decoders">Makes the decoder for a track: Media Foundation's when it has one, else the managed one.</param>
    /// <param name="outputs">Makes the WASAPI sound output, or gives <see langword="null"/> when there is none.</param>
    /// <returns>The media platform.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IMediaPlatform CreateMedia(Func<MediaTrack, VideoDecoder?> decoders, Func<IStreamingAudioOutput?> outputs) => new SystemMediaPlatform(decoders, outputs);
}
