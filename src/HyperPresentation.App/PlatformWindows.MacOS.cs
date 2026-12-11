// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.App;

/// <summary>Opens AppKit windows, which the macOS targets support.</summary>
internal static class PlatformWindows
{
    /// <summary>Opens an AppKit window.</summary>
    /// <param name="platform">The platform the app runs on, which a macOS target only builds for.</param>
    /// <param name="applicationId">The app's id, which macOS takes from the app bundle instead.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its screen reader bridge.</returns>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AccessibleWindow Open(NativePlatform platform, string applicationId, RenderBackendPreference preference, ILogger logger) =>
        // Excluded because it opens a real AppKit window, which needs the main thread of an app bundle; the CocoaWindowRun app
        // opens one through MacOSPlatform, and the macOS test app runs the tests on the thread pool.
        MacOSPlatform.Open(preference);
}
