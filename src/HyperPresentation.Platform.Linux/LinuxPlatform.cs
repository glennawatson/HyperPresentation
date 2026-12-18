// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Linux;

/// <summary>Opens an app's window on Linux, published to screen readers through AT-SPI.</summary>
public static class LinuxPlatform
{
    /// <summary>The key of the assembly metadata the build records the app's id under.</summary>
    private const string ApplicationIdKey = "HyperPresentation.AppId";

    /// <summary>Opens a window under the app id the build recorded in the program, as <see cref="ReadApplicationId"/> finds it.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference) => Open(preference, NullLogger.Instance);

    /// <summary>Opens a window as <see cref="Open(RenderBackendPreference)"/> does, reporting accessibility problems to a logger.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger accessibility problems and the errors an X server reports are sent to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference, ILogger logger) =>
        Open(ReadApplicationId(Assembly.GetEntryAssembly()), preference, logger);

    /// <summary>Opens a window on the best window system the session offers, drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>, which compositors use to find its icon.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference) =>
        Open(applicationId, preference, NullLogger.Instance);

    /// <summary>Opens a window as <see cref="Open(string, RenderBackendPreference)"/> does, reporting accessibility problems to a logger.</summary>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger accessibility problems and the errors an X server reports are sent to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference, ILogger logger) =>
        Open(applicationId, preference, logger, LinuxWindows.ChooseSystem());

    /// <summary>Opens a window on a window system asked for by name, whatever the session is.</summary>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="logger">Where the errors an X server reports for the window's requests go.</param>
    /// <param name="system">The window system.</param>
    /// <returns>The window, with accessibility.</returns>
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference, ILogger logger, LinuxWindowSystem system)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        var accessibility = new AtSpiAccessibilityBridge(logger);
        try
        {
            return new(LinuxWindows.OpenOn(system, RenderBackendChoices.Choose(preference), accessibility, applicationId, logger), accessibility);
        }
        catch
        {
            accessibility.Dispose();
            throw;
        }
    }

    /// <summary>Reads the app id the build recorded in a program, which is the <c>id</c> of its <c>app.ui.json</c>.</summary>
    /// <param name="assembly">The program's entry assembly, or <see langword="null"/> when it has no managed entry point.</param>
    /// <returns>The recorded id; without one, the assembly's name, and without an assembly, the program's name.</returns>
    public static string ReadApplicationId(Assembly? assembly)
    {
        if (assembly is null)
        {
            return AppDomain.CurrentDomain.FriendlyName;
        }

        foreach (var entry in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (entry.Key == ApplicationIdKey)
            {
                return entry.Value!;
            }
        }

        return assembly.GetName().Name!;
    }
}
