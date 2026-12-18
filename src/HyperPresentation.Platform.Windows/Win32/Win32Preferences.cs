// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Reads a person's preferences from Windows.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Preferences
{
    /// <summary>The HCF_HIGHCONTRASTON flag.</summary>
    private const uint HighContrastOn = 0x1;

    /// <summary>The SPI_GETHIGHCONTRAST action.</summary>
    private const uint GetHighContrast = 0x0042;

    /// <summary>The SPI_GETCLIENTAREAANIMATION action.</summary>
    private const uint GetClientAreaAnimation = 0x1042;

    /// <summary>The words of a HIGHCONTRAST structure in a 64 bit process: its size, its flags and a pointer.</summary>
    private const int HighContrastWords = 4;

    /// <summary>The characters a locale name fits in, from LOCALE_NAME_MAX_LENGTH.</summary>
    private const int LocaleLength = 85;

    /// <summary>The bytes of a SYSTEM_POWER_STATUS structure.</summary>
    private const int PowerStatusBytes = 12;

    /// <summary>Where SystemStatusFlag sits in a SYSTEM_POWER_STATUS structure.</summary>
    private const int StatusFlagOffset = 3;

    /// <summary>The percent of the usual text size.</summary>
    private const double Percent = 100;

    /// <summary>Reads the preferences.</summary>
    /// <returns>The preferences.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static SystemPreferences Read() => From(ReadValues());

    /// <summary>Reads the preferences again, making nothing when the system says what it said before.</summary>
    /// <param name="previous">The preferences read before.</param>
    /// <returns>The preferences, which are <paramref name="previous"/> itself when none has changed.</returns>
    public static SystemPreferences Read(SystemPreferences previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        return From(ReadValues(previous.Locale), previous);
    }

    /// <summary>Reads what the system's values say, keeping the preferences already made when they say the same.</summary>
    /// <param name="values">The values.</param>
    /// <param name="previous">The preferences read before.</param>
    /// <returns>The preferences, which are <paramref name="previous"/> itself when none has changed.</returns>
    public static SystemPreferences From(in Win32PreferenceValues values, SystemPreferences previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        var theme = ThemeOf(values.AppsUseLightTheme);
        var contrast = (values.HighContrastFlags & HighContrastOn) != 0;
        var scale = ScaleOf(values.TextScalePercent);
        var saving = values.SystemStatusFlag == 1;
        var same = theme == previous.Theme && contrast == previous.HighContrast && !values.ClientAreaAnimation == previous.ReducedMotion
            && BitConverter.DoubleToInt64Bits(scale) == BitConverter.DoubleToInt64Bits(previous.TextScale)
            && saving == previous.PowerSaving && values.Locale == previous.Locale;
        return same ? previous : new(theme, contrast, !values.ClientAreaAnimation, scale, values.Locale, saving);
    }

    /// <summary>Reads values as preferences.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The preferences.</returns>
    public static SystemPreferences From(in Win32PreferenceValues values) => new(
        ThemeOf(values.AppsUseLightTheme),
        (values.HighContrastFlags & HighContrastOn) != 0,
        !values.ClientAreaAnimation,
        ScaleOf(values.TextScalePercent),
        values.Locale,
        values.SystemStatusFlag == 1);

    /// <summary>Reads the values from the system.</summary>
    /// <returns>The values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Win32PreferenceValues ReadValues() => ReadValues(string.Empty);

    /// <summary>Reads the system's values, giving back a locale name already known rather than making it again.</summary>
    /// <param name="knownLocale">The locale name read before.</param>
    /// <returns>The values.</returns>
    public static Win32PreferenceValues ReadValues(string knownLocale)
    {
        ArgumentNullException.ThrowIfNull(knownLocale);
        Span<uint> contrast = stackalloc uint[HighContrastWords];
        contrast[0] = HighContrastWords * sizeof(uint);
        var contrastRead = NativeMethods.SystemParametersInfo(GetHighContrast, contrast[0], ref contrast[0], 0) != 0;

        // Animation is taken as on when the system does not say.
        var animationRead = NativeMethods.SystemParametersInfo(GetClientAreaAnimation, 0, out var animation, 0) != 0;

        Span<ushort> name = stackalloc ushort[LocaleLength];
        var length = NativeMethods.GetUserDefaultLocaleName(ref name[0], name.Length);

        Span<byte> power = stackalloc byte[PowerStatusBytes];
        var powerRead = NativeMethods.GetSystemPowerStatus(ref power[0]) != 0;

        // Microsoft documents neither value; WPF reads AppsUseLightTheme this way, and Flutter's engine reads TextScaleFactor as a percentage.
        var light = ReadCurrentUser(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme");
        var scale = ReadCurrentUser(@"Software\Microsoft\Accessibility", "TextScaleFactor");
        var locale = length > 1 ? MemoryMarshal.Cast<ushort, char>(name[..(length - 1)]) : default;
        return new(
            light,
            contrastRead ? contrast[1] : 0,
            !animationRead || animation != 0,
            scale > 0 ? (uint)scale : 0,
            locale.SequenceEqual(knownLocale) ? knownLocale : new(locale),
            powerRead ? power[StatusFlagOffset] : (byte)0);
    }

    /// <summary>Reads the theme from the personalisation value.</summary>
    /// <param name="appsUseLightTheme">The value, or a negative number when it is missing.</param>
    /// <returns>The theme.</returns>
    private static SystemTheme ThemeOf(long appsUseLightTheme)
    {
        if (appsUseLightTheme < 0)
        {
            return SystemTheme.Unknown;
        }

        return appsUseLightTheme == 0 ? SystemTheme.Dark : SystemTheme.Light;
    }

    /// <summary>Reads a text size given as a percentage, which is zero when the system does not say.</summary>
    /// <param name="percent">The percentage.</param>
    /// <returns>The scale.</returns>
    private static double ScaleOf(uint percent) => percent == 0 ? 1 : percent / Percent;

    /// <summary>Reads a number from the current user's registry.</summary>
    /// <param name="subKeyPath">The path of the registry folder.</param>
    /// <param name="valueName">The value's name.</param>
    /// <returns>The number, or -1 when it cannot be read.</returns>
    private static long ReadCurrentUser(string subKeyPath, string valueName)
    {
        var size = (uint)sizeof(uint);
        return NativeMethods.ReadCurrentUserNumber(subKeyPath, valueName, out var number, ref size) == 0 ? number : -1;
    }
}
