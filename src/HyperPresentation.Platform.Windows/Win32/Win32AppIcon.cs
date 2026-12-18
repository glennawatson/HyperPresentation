// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>
/// Loads the icon of the running executable for its windows. The compiler puts a project's <c>ApplicationIcon</c> in the executable
/// under the resource id of IDI_APPLICATION, and <c>LoadImageW</c> picks the image that fits the size asked for
/// (<see href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-loadimagew"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public static class Win32AppIcon
{
    /// <summary>The system metric of the large icon's side, SM_CXICON.</summary>
    public static readonly int Large = 11;

    /// <summary>The system metric of the small icon's side, SM_CXSMICON.</summary>
    public static readonly int Small = 49;

    /// <summary>The resource id the compiler gives an application's icon.</summary>
    private const nint ApplicationResource = 32_512;

    /// <summary>The IMAGE_ICON type.</summary>
    private const uint IconImage = 1;

    /// <summary>LR_SHARED: the system keeps the handle and frees it, and gives the same one when asked again.</summary>
    private const uint Shared = 0x8000;

    /// <summary>Loads the executable's icon at the system's size for one use.</summary>
    /// <param name="module">The module that holds the icon.</param>
    /// <param name="metric"><see cref="Large"/> or <see cref="Small"/>.</param>
    /// <returns>The icon, which the system owns, or 0 when the module has none.</returns>
    public static nint Load(nint module, int metric)
    {
        var side = NativeMethods.GetSystemMetrics(metric);
        return NativeMethods.LoadImage(module, ApplicationResource, IconImage, side, side, Shared);
    }
}
