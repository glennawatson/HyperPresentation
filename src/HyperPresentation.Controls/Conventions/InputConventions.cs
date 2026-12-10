// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Conventions;

/// <summary>
/// The habits of a platform the controls follow, so a window feels native without the app asking. The platform layers report
/// Command as <see cref="KeyModifiers.Control"/> on macOS, so Control already means the shortcut key everywhere.
/// </summary>
/// <param name="Word">The modifier that moves the caret by word: Option on macOS, Control elsewhere.</param>
/// <param name="CommandArrows">Whether Command with the arrows goes to a line's or the text's ends, as on macOS.</param>
/// <param name="ButtonOrder">Where a dialog's default button goes.</param>
/// <param name="SymbolShortcuts">Whether shortcuts are written with symbols, such as ⌘S, rather than words, such as Ctrl+S.</param>
[DebuggerDisplay("InputConventions: word {Word}, buttons {ButtonOrder}")]
public readonly record struct InputConventions(KeyModifiers Word, bool CommandArrows, DialogButtonOrder ButtonOrder, bool SymbolShortcuts)
{
    /// <summary>Gets the conventions of macOS.</summary>
    public static InputConventions MacOS { get; } = new(KeyModifiers.Alt, true, DialogButtonOrder.AffirmativeLast, true);

    /// <summary>Gets the conventions of Windows.</summary>
    public static InputConventions Windows { get; } = new(KeyModifiers.Control, false, DialogButtonOrder.AffirmativeFirst, false);

    /// <summary>Gets the conventions of KDE Plasma.</summary>
    public static InputConventions Kde { get; } = new(KeyModifiers.Control, false, DialogButtonOrder.AffirmativeFirst, false);

    /// <summary>Gets the conventions of GNOME and the other Linux desktops.</summary>
    public static InputConventions Gnome { get; } = new(KeyModifiers.Control, false, DialogButtonOrder.AffirmativeLast, false);

    /// <summary>Finds the conventions of the platform the app runs on and, on Linux, the desktop the environment names.</summary>
    /// <returns>The conventions, read afresh on each call so nothing is kept for the process.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static InputConventions FromEnvironment() => Detect(Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP"));

    /// <summary>Finds the conventions for the running platform and, on Linux, its desktop.</summary>
    /// <param name="desktop">The desktop's name, as XDG_CURRENT_DESKTOP gives it, or <see langword="null"/>.</param>
    /// <returns>The conventions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static InputConventions Detect(string? desktop) => Detect(desktop, OperatingSystem.IsMacOS(), OperatingSystem.IsWindows());

    /// <summary>Finds the conventions for a platform and, on Linux, its desktop.</summary>
    /// <param name="desktop">The desktop's name, as XDG_CURRENT_DESKTOP gives it, or <see langword="null"/>.</param>
    /// <param name="isMacOS">Whether the platform is macOS.</param>
    /// <param name="isWindows">Whether the platform is Windows.</param>
    /// <returns>The conventions.</returns>
    internal static InputConventions Detect(string? desktop, bool isMacOS, bool isWindows)
    {
        if (isMacOS)
        {
            return MacOS;
        }

        if (isWindows)
        {
            return Windows;
        }

        return desktop?.Contains("KDE", StringComparison.OrdinalIgnoreCase) == true ? Kde : Gnome;
    }
}
