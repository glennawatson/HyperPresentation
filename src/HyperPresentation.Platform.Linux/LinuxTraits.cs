// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux;

/// <summary>What Linux windows tell the controls about themselves, which follows the desktop the environment names.</summary>
public static class LinuxTraits
{
    /// <summary>Finds the traits of the desktop the environment names, read afresh on each call so nothing is kept for the process.</summary>
    /// <returns>The traits.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PlatformTraits FromEnvironment() => For(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"));

    /// <summary>Finds the traits of a desktop.</summary>
    /// <param name="desktop">The desktop's name, as <c>XDG_CURRENT_DESKTOP</c> gives it, or <see langword="null"/>.</param>
    /// <returns>KDE's conventions for KDE, and GNOME's for every other desktop.</returns>
    public static PlatformTraits For(string? desktop) => new(
        desktop?.Contains("KDE", StringComparison.OrdinalIgnoreCase) == true ? InputConventions.Kde : InputConventions.Gnome,
        RenderBackendKind.Vulkan);
}
