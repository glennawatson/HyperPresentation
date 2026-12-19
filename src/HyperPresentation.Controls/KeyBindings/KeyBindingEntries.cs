// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Puts saved keys over the keys commands come with.</summary>
internal static class KeyBindingEntries
{
    /// <summary>A table entry for a chord that was a control command's key until someone rebound the command, which does nothing now.</summary>
    private const int Suppressed = -2;

    /// <summary>Applies a translation table entry.</summary>
    /// <param name="chord">The chord pressed.</param>
    /// <param name="turned">The table entry.</param>
    /// <param name="extra">The modifier bits to add to a turned chord.</param>
    /// <returns>The chord to act on.</returns>
    internal static KeyChord Apply(KeyChord chord, int turned, int extra) => turned switch
    {
        KeyBindingSnapshot.Pass => chord,
        Suppressed => default,
        _ => KeyBindingSnapshot.ChordOf(turned | extra),
    };

    /// <summary>Gets the scope of a binding, which is the host's for an action that names none.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The scope.</returns>
    internal static string ScopeOf(KeyBinding binding) => string.IsNullOrEmpty(binding.Action.Scope) ? KeyScopes.App : binding.Action.Scope;

    /// <summary>Fills a scope's table: for each slot, the first binding of the scope that holds the chord.</summary>
    /// <param name="bindings">The bindings.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>The table.</returns>
    internal static int[] Fill(KeyBinding[] bindings, string scope)
    {
        var table = new int[KeyBindingSnapshot.Slots];
        Array.Fill(table, -1);
        for (var i = 0; i < bindings.Length; i++)
        {
            if (!string.Equals(ScopeOf(bindings[i]), scope, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var chord in bindings[i].Chords)
            {
                var slot = KeyBindingSnapshot.SlotOf(chord);
                if (slot >= 0 && table[slot] < 0)
                {
                    table[slot] = i;
                }
            }
        }

        return table;
    }

    /// <summary>
    /// Builds what each chord turns into for the controls: a chord bound to a command becomes the command's own first default chord,
    /// and a default chord of a command that someone rebound, and that no command has now, does nothing.
    /// </summary>
    /// <param name="bindings">The bindings.</param>
    /// <param name="table">The control scope's table of holders.</param>
    /// <returns>The translation, by slot.</returns>
    internal static int[] Translation(KeyBinding[] bindings, int[] table)
    {
        var turned = new int[KeyBindingSnapshot.Slots];
        Array.Fill(turned, KeyBindingSnapshot.Pass);
        for (var slot = 0; slot < KeyBindingSnapshot.Slots; slot++)
        {
            if (table[slot] >= 0 && KeyBindingSnapshot.SlotOf(bindings[table[slot]].Action.Defaults.FirstOrDefault()) is var own and >= 0)
            {
                turned[slot] = own;
            }
        }

        foreach (var binding in bindings)
        {
            if (!string.Equals(ScopeOf(binding), KeyScopes.Controls, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var chord in binding.Action.Defaults)
            {
                var slot = KeyBindingSnapshot.SlotOf(chord);
                if (slot >= 0 && turned[slot] == KeyBindingSnapshot.Pass)
                {
                    turned[slot] = Suppressed;
                }
            }
        }

        return turned;
    }
}
