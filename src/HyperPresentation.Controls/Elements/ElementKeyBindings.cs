// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Puts every key a window receives through the host's <see cref="KeyBindingRegistry"/> before the controls see it. A key rebound to a
/// control command becomes that command's own key, a key a rebound command used to have does nothing, and a key bound to a host
/// action that no control used invokes the action. It reads one snapshot of the table, takes no lock and allocates nothing.
/// </summary>
public static class ElementKeyBindings
{
    /// <summary>Routes a key going down.</summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The key event.</param>
    /// <returns><see langword="true"/> when a control or a host action used the key.</returns>
    public static bool Handle(ElementHost host, in WindowEvent windowEvent)
    {
        ArgumentNullException.ThrowIfNull(host);

        // A field that records the next chord must see the keys as they were pressed, even ones that are bound, so any chord can be chosen.
        if (host.Focused is ShortcutField { IsEnabled: true })
        {
            return ElementInput.Route(host, in windowEvent);
        }

        var snapshot = host.KeyBindings.Snapshot;
        var pressed = new KeyChord(windowEvent.Key, windowEvent.Held);
        var turned = snapshot.Translate(pressed);
        if (turned == pressed)
        {
            return ElementInput.Route(host, in windowEvent) || Invoke(host, snapshot, pressed);
        }

        // An empty chord means the key was a control command's until it was rebound, so no control gets it.
        var used = !turned.IsEmpty && ElementInput.Route(host, windowEvent with { Code = (uint)turned.Key, Modifiers = (uint)turned.Modifiers });
        return used || Invoke(host, snapshot, pressed);
    }

    /// <summary>Gets whether a chord chooses a menu item: a key of an action the item names, or the item's own key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <param name="pressed">The chord pressed.</param>
    /// <returns><see langword="true"/> when the chord is one of the item's shortcuts.</returns>
    public static bool Matches(ElementHost host, MenuItem item, KeyChord pressed) =>
        item.ActionId.Length > 0 && host.KeyBindings.Snapshot.TryGet(item.ActionId, out var binding)
            ? binding.Chords.Contains(pressed)
            : item.ShortcutKey != Core.Input.Key.Other && new KeyChord(item.ShortcutKey, item.ShortcutModifiers) == pressed;

    /// <summary>Gets the first shortcut of a menu item, the one its row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <returns>The chord, or the empty chord when the item has none.</returns>
    public static KeyChord ShortcutOf(ElementHost host, MenuItem item)
    {
        if (item.ActionId.Length > 0 && host.KeyBindings.Snapshot.TryGet(item.ActionId, out var binding))
        {
            return binding.Chords.IsDefaultOrEmpty ? default : binding.Chords[0];
        }

        return item.ShortcutKey == Core.Input.Key.Other ? default : new(item.ShortcutKey, item.ShortcutModifiers);
    }

    /// <summary>Invokes the host action a chord is bound to.</summary>
    /// <param name="host">The host.</param>
    /// <param name="snapshot">The bindings the key was read against.</param>
    /// <param name="pressed">The chord pressed.</param>
    /// <returns><see langword="true"/> when an action has the chord.</returns>
    private static bool Invoke(ElementHost host, KeyBindingSnapshot snapshot, KeyChord pressed)
    {
        var index = snapshot.FindHostAction(pressed);
        if (index < 0)
        {
            return false;
        }

        host.KeyBindings.Invoke(snapshot.Bindings[index]);
        return true;
    }
}
