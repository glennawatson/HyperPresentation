// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// Every binding as it was at one moment, with the tables that find a chord's action. A snapshot never changes after it is made, so
/// any number of threads can read one with no lock; a <see cref="KeyBindingRegistry"/> swaps in a new snapshot when a binding changes.
/// A lookup is one array read and allocates nothing.
/// </summary>
[DebuggerDisplay("KeyBindingSnapshot: version {Version}, {Bindings.Length} bindings")]
public sealed class KeyBindingSnapshot
{
    /// <summary>A table entry for a chord no control command uses, which passes through unchanged.</summary>
    internal const int Pass = -1;

    /// <summary>The number of bits the modifiers take in a slot.</summary>
    private const int ModifierBits = 4;

    /// <summary>The modifier bits of a slot.</summary>
    private const int ModifierMask = (1 << ModifierBits) - 1;

    /// <summary>The largest key number a slot holds.</summary>
    private const int KeyLimit = 128;

    /// <summary>The bindings, in the order they were defined.</summary>
    private readonly KeyBinding[] _bindings;

    /// <summary>The position of each binding by its id.</summary>
    private readonly Dictionary<string, int> _ids;

    /// <summary>The scopes, by name.</summary>
    private readonly string[] _scopes;

    /// <summary>For each scope, the binding that holds a chord in each slot, or -1.</summary>
    private readonly int[][] _tables;

    /// <summary>For the control scope, what a chord in each slot turns into: -1 for itself, -2 for nothing, else another slot.</summary>
    private readonly int[] _translation;

    /// <summary>The positions in the scopes of the scopes that are not the controls'.</summary>
    private readonly int[] _hostScopes;

    /// <summary>Initializes a new instance of the <see cref="KeyBindingSnapshot"/> class.</summary>
    /// <param name="bindings">The bindings; the snapshot takes the array and nobody may change it afterwards.</param>
    /// <param name="pending">The chords chosen for actions not defined yet.</param>
    /// <param name="version">The number of the snapshot, one more than the one before it.</param>
    public KeyBindingSnapshot(KeyBinding[] bindings, ImmutableArray<KeyOverride> pending, int version)
    {
        _bindings = bindings;
        Pending = pending;
        Version = version;
        _ids = [with(bindings.Length, StringComparer.Ordinal)];
        var scopes = new List<string>();
        for (var i = 0; i < bindings.Length; i++)
        {
            _ids[bindings[i].Action.Id] = i;
            if (scopes.IndexOf(KeyBindingEntries.ScopeOf(bindings[i])) < 0)
            {
                scopes.Add(KeyBindingEntries.ScopeOf(bindings[i]));
            }
        }

        _scopes = [.. scopes];
        _tables = new int[_scopes.Length][];
        var hosts = new List<int>();
        var controls = -1;
        for (var s = 0; s < _scopes.Length; s++)
        {
            _tables[s] = KeyBindingEntries.Fill(bindings, _scopes[s]);
            if (string.Equals(_scopes[s], KeyScopes.Controls, StringComparison.Ordinal))
            {
                controls = s;
            }
            else
            {
                hosts.Add(s);
            }
        }

        _hostScopes = [.. hosts];
        _translation = controls < 0 ? [] : KeyBindingEntries.Translation(bindings, _tables[controls]);
    }

    /// <summary>Gets the number of chord slots in a table: a key of up to 7 bits and 4 modifier bits.</summary>
    public static int Slots { get; } = KeyLimit << ModifierBits;

    /// <summary>Gets the number of the snapshot, which grows by one with each change.</summary>
    public int Version { get; }

    /// <summary>Gets the bindings, in the order they were defined.</summary>
    public ImmutableArray<KeyBinding> Bindings => ImmutableCollectionsMarshal.AsImmutableArray(_bindings);

    /// <summary>Gets the chords chosen for actions that are not defined yet.</summary>
    public ImmutableArray<KeyOverride> Pending { get; }

    /// <summary>Gets the scopes the bindings are in.</summary>
    public ReadOnlySpan<string> Scopes => _scopes;

    /// <summary>Gets the slot of a chord.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns>The slot, or -1 for the empty chord or a key too large to hold.</returns>
    public static int SlotOf(KeyChord chord)
    {
        var key = (int)chord.Key;
        return key is > 0 and < KeyLimit ? (key << ModifierBits) | ((int)chord.Modifiers & ModifierMask) : -1;
    }

    /// <summary>Gets the chord of a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The chord.</returns>
    public static KeyChord ChordOf(int slot) => new((Key)(slot >> ModifierBits), (KeyModifiers)(slot & ModifierMask));

    /// <summary>Finds a binding by the action's id.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The binding's position, or -1 when there is none.</returns>
    public int IndexOf(string id) => _ids.TryGetValue(id, out var index) ? index : -1;

    /// <summary>Finds a binding by the action's id as characters.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The binding's position, or -1 when there is none.</returns>
    public int IndexOf(ReadOnlySpan<char> id) => _ids.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(id, out var index) ? index : -1;

    /// <summary>Gets a binding by the action's id.</summary>
    /// <param name="id">The id.</param>
    /// <param name="binding">The binding.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    public bool TryGet(string id, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out KeyBinding? binding)
    {
        if (_ids.TryGetValue(id, out var index))
        {
            binding = _bindings[index];
            return true;
        }

        binding = null;
        return false;
    }

    /// <summary>
    /// Turns the chord a person pressed into the chord the controls understand. A key rebound to a control command becomes that
    /// command's own key, so no control needs to know about rebinding. A key a rebound command used to have does nothing. Shift is kept
    /// when a command's key is bound without it, so rebinding "move left" also rebinds extending the selection leftward. Every other chord
    /// is returned as it came. This allocates nothing and takes no lock.
    /// </summary>
    /// <param name="chord">The chord pressed.</param>
    /// <returns>The chord to act on, or the empty chord when the key does nothing now.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public KeyChord Translate(KeyChord chord)
    {
        var slot = SlotOf(chord);
        if (slot < 0 || _translation.Length == 0)
        {
            return chord;
        }

        var turned = _translation[slot];
        return turned == Pass && (chord.Modifiers & KeyModifiers.Shift) != 0 ? TranslateShifted(chord, slot) : KeyBindingEntries.Apply(chord, turned, 0);
    }

    /// <summary>Finds the action of a host scope a chord is bound to. This allocates nothing and takes no lock.</summary>
    /// <param name="chord">The chord pressed.</param>
    /// <returns>The binding's position, or -1 when no host action has the chord.</returns>
    public int FindHostAction(KeyChord chord)
    {
        var slot = SlotOf(chord);
        if (slot < 0)
        {
            return -1;
        }

        foreach (var scope in _hostScopes)
        {
            var found = _tables[scope][slot];
            if (found >= 0)
            {
                return found;
            }
        }

        return -1;
    }

    /// <summary>Finds the action of a scope a chord is bound to. This allocates nothing and takes no lock.</summary>
    /// <param name="scope">The scope's name.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>The binding's position, or -1 when none has the chord.</returns>
    public int Find(string scope, KeyChord chord)
    {
        var slot = SlotOf(chord);
        var at = Array.IndexOf(_scopes, scope);
        return slot < 0 || at < 0 ? -1 : _tables[at][slot];
    }

    /// <summary>Finds the other actions in an action's scope that already have a chord.</summary>
    /// <param name="id">The action that would take the chord.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>The actions that have it now, not counting the action itself; empty when there are none.</returns>
    public ImmutableArray<KeyBinding> Conflicts(string id, KeyChord chord)
    {
        if (chord.IsEmpty || !_ids.TryGetValue(id, out var own))
        {
            return [];
        }

        var scope = KeyBindingEntries.ScopeOf(_bindings[own]);
        var found = ImmutableArray.CreateBuilder<KeyBinding>();
        for (var i = 0; i < _bindings.Length; i++)
        {
            if (i != own && string.Equals(KeyBindingEntries.ScopeOf(_bindings[i]), scope, StringComparison.Ordinal) && _bindings[i].Chords.Contains(chord))
            {
                found.Add(_bindings[i]);
            }
        }

        return found.ToImmutable();
    }

    /// <summary>Finds every chord that two actions of one scope share.</summary>
    /// <returns>The pairs of bindings that share a chord, such as after a file was loaded; empty when none do.</returns>
    public ImmutableArray<KeyConflict> AllConflicts()
    {
        var found = ImmutableArray.CreateBuilder<KeyConflict>();
        for (var i = 0; i < _bindings.Length; i++)
        {
            foreach (var chord in _bindings[i].Chords)
            {
                AddConflicts(found, i, chord);
            }
        }

        return found.ToImmutable();
    }

    /// <summary>Turns a chord held with Shift whose own slot is not a command's by looking at the chord without Shift.</summary>
    /// <param name="chord">The chord, which has Shift.</param>
    /// <param name="slot">Its slot.</param>
    /// <returns>The chord to act on.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private KeyChord TranslateShifted(KeyChord chord, int slot) => KeyBindingEntries.Apply(chord, _translation[slot & ~(int)KeyModifiers.Shift], (int)KeyModifiers.Shift);

    /// <summary>Adds the conflicts of one chord of one binding with the bindings after it.</summary>
    /// <param name="found">The conflicts found so far.</param>
    /// <param name="index">The binding's position.</param>
    /// <param name="chord">The chord.</param>
    private void AddConflicts(ImmutableArray<KeyConflict>.Builder found, int index, KeyChord chord)
    {
        var scope = KeyBindingEntries.ScopeOf(_bindings[index]);
        for (var other = index + 1; other < _bindings.Length; other++)
        {
            if (string.Equals(KeyBindingEntries.ScopeOf(_bindings[other]), scope, StringComparison.Ordinal) && _bindings[other].Chords.Contains(chord))
            {
                found.Add(new(_bindings[index], _bindings[other], chord));
            }
        }
    }
}
