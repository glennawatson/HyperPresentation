// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Tells which window messages are the system's news.</summary>
/// <remarks>
/// Sources: WM_SETTINGCHANGE, WM_THEMECHANGED, WM_DWMCOLORIZATIONCOLORCHANGED, WM_DISPLAYCHANGE, WM_QUERYENDSESSION and
/// WM_POWERBROADCAST with PBT_APMSUSPEND, PBT_APMRESUMEAUTOMATIC and PBT_APMPOWERSTATUSCHANGE.
/// </remarks>
public static class Win32SystemMessages
{
    /// <summary>The WM_QUERYENDSESSION message.</summary>
    private const uint QueryEndSession = 0x0011;

    /// <summary>The WM_SETTINGCHANGE message.</summary>
    private const uint SettingChange = 0x001A;

    /// <summary>The WM_DISPLAYCHANGE message.</summary>
    private const uint DisplayChange = 0x007E;

    /// <summary>The WM_POWERBROADCAST message.</summary>
    private const uint PowerBroadcast = 0x0218;

    /// <summary>The WM_THEMECHANGED message.</summary>
    private const uint ThemeChanged = 0x031A;

    /// <summary>The WM_DWMCOLORIZATIONCOLORCHANGED message.</summary>
    private const uint ColorizationChanged = 0x0320;

    /// <summary>The PBT_APMSUSPEND event.</summary>
    private const nuint Suspend = 0x4;

    /// <summary>The PBT_APMPOWERSTATUSCHANGE event.</summary>
    private const nuint PowerStatusChange = 0xA;

    /// <summary>The PBT_APMRESUMEAUTOMATIC event, which every wake sends.</summary>
    private const nuint ResumeAutomatic = 0x12;

    /// <summary>Reads a message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <returns>What it tells.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Win32SystemMessage Read(uint message, nuint primary) => message switch
    {
        SettingChange or ThemeChanged or ColorizationChanged => Win32SystemMessage.Preferences,
        DisplayChange => Win32SystemMessage.Displays,
        QueryEndSession => Win32SystemMessage.SessionEnding,
        PowerBroadcast => ReadPower(primary),
        _ => Win32SystemMessage.None,
    };

    /// <summary>Reads a power event.</summary>
    /// <param name="powerEvent">The event.</param>
    /// <returns>What it tells.</returns>
    private static Win32SystemMessage ReadPower(nuint powerEvent) => powerEvent switch
    {
        Suspend => Win32SystemMessage.Suspending,
        ResumeAutomatic => Win32SystemMessage.Resumed,
        PowerStatusChange => Win32SystemMessage.Preferences,
        _ => Win32SystemMessage.None,
    };
}
