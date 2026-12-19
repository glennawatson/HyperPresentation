// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Decides when access keys are underlined. Desktops draw them only while they are of use: while Alt is held, and while a menu that
/// the keyboard opened stays open. A pointer press puts them away, so a menu opened with the mouse never shows them.
/// </summary>
internal static class ElementAccessKeys
{
    /// <summary>Updates whether the host shows access keys for an event, and draws again when that changed.</summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The event.</param>
    internal static void Track(ElementHost host, in WindowEvent windowEvent)
    {
        var shown = windowEvent.Kind switch
        {
            WindowEventKind.KeyDown or WindowEventKind.KeyUp => (windowEvent.Held & KeyModifiers.Alt) != 0
                || (windowEvent.Kind == WindowEventKind.KeyDown && windowEvent.Key == Key.F10 && windowEvent.Held == KeyModifiers.None)
                || (host.IsMenuOpen && host.AccessKeysShown),

            // A window switched away from with Alt and Tab never hears Alt come up.
            WindowEventKind.PointerDown or WindowEventKind.StateChanged => false,
            _ => host.AccessKeysShown,
        };

        if (shown == host.AccessKeysShown)
        {
            return;
        }

        host.AccessKeysShown = shown;
        host.Invalidate(false);
    }
}
