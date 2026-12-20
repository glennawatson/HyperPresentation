// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Decides when access keys are underlined. Desktops draw them only while they are of use: while Alt is held, and while a menu that
/// the keyboard opened stays open. A pointer press puts them away, so a menu opened with the mouse never shows them.
/// </summary>
internal static class ElementAccessKeys
{
    /// <summary>Shows access keys while Alt is held, for F10, and while a menu that shows them stays open.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key that went down.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void KeyDown(ElementHost host, in KeyInput key) =>
        Show(host, IsWanted(host, key.Held) || (key.Key == Key.F10 && key.Held == KeyModifiers.None));

    /// <summary>Puts access keys away once Alt comes up, unless a menu that shows them is open.</summary>
    /// <param name="host">The host.</param>
    /// <param name="held">The modifier keys still held.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void KeyUp(ElementHost host, KeyModifiers held) => Show(host, IsWanted(host, held));

    /// <summary>Puts access keys away.</summary>
    /// <param name="host">The host.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Hide(ElementHost host) => Show(host, false);

    /// <summary>Gets whether the keys held, or an open menu, call for access keys.</summary>
    /// <param name="host">The host.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool IsWanted(ElementHost host, KeyModifiers held) => (held & KeyModifiers.Alt) != 0 || (host.IsMenuOpen && host.AccessKeysShown);

    /// <summary>Shows or hides access keys, and draws again when that changed.</summary>
    /// <param name="host">The host.</param>
    /// <param name="shown">Whether to show them.</param>
    private static void Show(ElementHost host, bool shown)
    {
        if (shown == host.AccessKeysShown)
        {
            return;
        }

        host.AccessKeysShown = shown;
        host.Invalidate(false);
    }
}
