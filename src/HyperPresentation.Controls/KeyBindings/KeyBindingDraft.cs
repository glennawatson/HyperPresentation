// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// A copy of a snapshot's bindings a writer changes before it builds the next snapshot. Only the writer that holds the registry's lock
/// touches a draft, so it needs no locking of its own.
/// </summary>
[DebuggerDisplay("KeyBindingDraft: {_bindings.Count} bindings")]
public sealed class KeyBindingDraft
{
    /// <summary>The bindings.</summary>
    private readonly List<KeyBinding> _bindings;

    /// <summary>The chords chosen for actions not defined yet.</summary>
    private readonly List<KeyOverride> _pending;

    /// <summary>Initializes a new instance of the <see cref="KeyBindingDraft"/> class.</summary>
    /// <param name="snapshot">The snapshot to copy.</param>
    public KeyBindingDraft(KeyBindingSnapshot snapshot)
    {
        _bindings = [.. snapshot.Bindings];
        _pending = [.. snapshot.Pending];
    }

    /// <summary>Finds a binding.</summary>
    /// <param name="id">The action's id.</param>
    /// <returns>The position, or -1.</returns>
    public int IndexOf(string id)
    {
        for (var i = 0; i < _bindings.Count; i++)
        {
            if (string.Equals(_bindings[i].Action.Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Defines an action, or replaces the description and standard chords of one with the same id.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/> when something changed.</returns>
    public bool Define(KeyAction action)
    {
        var at = IndexOf(action.Id);
        if (at >= 0)
        {
            var before = _bindings[at];
            var kept = Normalise(before.User, action.Defaults);
            _bindings[at] = new(action, action.Defaults, kept);
            return _bindings[at] != before;
        }

        var pending = PendingIndex(action.Id);
        ImmutableArray<KeyChord>? user = null;
        if (pending >= 0)
        {
            user = Normalise(_pending[pending].Chords, action.Defaults);
            _pending.RemoveAt(pending);
        }

        _bindings.Add(new(action, action.Defaults, user));
        return true;
    }

    /// <summary>Sets the chords a person chose for an action.</summary>
    /// <param name="id">The action's id.</param>
    /// <param name="chords">The chords.</param>
    /// <returns><see langword="true"/> when the action exists and its chords changed.</returns>
    public bool SetChords(string id, ImmutableArray<KeyChord> chords)
    {
        var at = IndexOf(id);
        if (at < 0)
        {
            return false;
        }

        var before = _bindings[at];
        var after = before with { User = Normalise(Distinct(chords), before.Standard) };
        if (after.IsChanged == before.IsChanged && after.Chords.AsSpan().SequenceEqual(before.Chords.AsSpan()))
        {
            return false;
        }

        _bindings[at] = after;
        return true;
    }

    /// <summary>Takes an action back to its standard chords.</summary>
    /// <param name="id">The action's id.</param>
    /// <returns><see langword="true"/> when the action exists and had been changed.</returns>
    public bool Reset(string id)
    {
        var at = IndexOf(id);
        if (at < 0 || !_bindings[at].IsChanged)
        {
            return false;
        }

        _bindings[at] = _bindings[at] with { User = null };
        return true;
    }

    /// <summary>Takes every action back to its standard chords, and drops the chords chosen for actions not defined.</summary>
    /// <returns><see langword="true"/> when something had been changed.</returns>
    public bool ResetAll()
    {
        var changed = _pending.Count > 0;
        _pending.Clear();
        for (var i = 0; i < _bindings.Count; i++)
        {
            if (!_bindings[i].IsChanged)
            {
                continue;
            }

            _bindings[i] = _bindings[i] with { User = null };
            changed = true;
        }

        return changed;
    }

    /// <summary>Applies a host's default file: it sets the standard chords and descriptions, and defines actions it names that are not known.</summary>
    /// <param name="file">The file.</param>
    public void ApplyDefaults(KeyBindingFile file)
    {
        foreach (var entry in file.Entries)
        {
            var at = IndexOf(entry.Action);
            if (at < 0)
            {
                _ = Define(Made(entry));
                continue;
            }

            var before = _bindings[at];
            var action = before.Action with
            {
                Label = entry.Label ?? before.Action.Label,
                Category = entry.Category ?? before.Action.Category,
                Description = entry.Description ?? before.Action.Description,
            };
            var standard = entry.Chords is { } chords ? Distinct(chords) : before.Standard;
            _bindings[at] = new(action, standard, Normalise(before.User, standard));
        }
    }

    /// <summary>Applies a person's override file: each entry with chords sets the action's chords, or is kept for an action defined later.</summary>
    /// <param name="file">The file.</param>
    public void ApplyOverrides(KeyBindingFile file)
    {
        foreach (var entry in file.Entries)
        {
            if (entry.Chords is not { } chords)
            {
                continue;
            }

            if (!SetChords(entry.Action, chords))
            {
                Keep(entry.Action, Distinct(chords));
            }
        }
    }

    /// <summary>Writes the person's changes as a file: one entry for each changed action, and the chords kept for actions not defined.</summary>
    /// <returns>The file.</returns>
    public KeyBindingFile Overrides()
    {
        var entries = ImmutableArray.CreateBuilder<KeyBindingEntry>();
        foreach (var binding in _bindings)
        {
            if (binding.User is { } user)
            {
                entries.Add(KeyBindingEntry.ForChords(binding.Action.Id, user));
            }
        }

        foreach (var pending in _pending)
        {
            entries.Add(KeyBindingEntry.ForChords(pending.Action, pending.Chords));
        }

        return KeyBindingFile.Create(entries.ToImmutable());
    }

    /// <summary>Builds the snapshot of the draft.</summary>
    /// <param name="version">The snapshot's number.</param>
    /// <returns>The snapshot.</returns>
    public KeyBindingSnapshot Build(int version) => new([.. _bindings], [.. _pending], version);

    /// <summary>Gets the chords without any that repeat or are empty.</summary>
    /// <param name="chords">The chords.</param>
    /// <returns>The chords, in their order.</returns>
    private static ImmutableArray<KeyChord> Distinct(ImmutableArray<KeyChord> chords)
    {
        if (chords.IsDefaultOrEmpty)
        {
            return [];
        }

        var kept = ImmutableArray.CreateBuilder<KeyChord>(chords.Length);
        foreach (var chord in chords)
        {
            if (!chord.IsEmpty && !kept.Contains(chord))
            {
                kept.Add(chord);
            }
        }

        return kept.ToImmutable();
    }

    /// <summary>Gives the chords a person chose, or <see langword="null"/> when they are the standard chords, so only differences are kept.</summary>
    /// <param name="user">The chords a person chose, or <see langword="null"/>.</param>
    /// <param name="standard">The standard chords.</param>
    /// <returns>The chords to keep.</returns>
    private static ImmutableArray<KeyChord>? Normalise(ImmutableArray<KeyChord>? user, ImmutableArray<KeyChord> standard) =>
        user is { } chosen && !chosen.AsSpan().SequenceEqual(standard.AsSpan()) ? chosen : null;

    /// <summary>Makes an action from a default file's entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The action.</returns>
    private static KeyAction Made(KeyBindingEntry entry) =>
        new(entry.Action, entry.Label ?? entry.Action, entry.Category ?? string.Empty, entry.Description ?? string.Empty, entry.Scope ?? KeyScopes.App, Distinct(entry.Chords ?? []));

    /// <summary>Keeps the chords chosen for an action that is not defined yet.</summary>
    /// <param name="action">The action's id.</param>
    /// <param name="chords">The chords.</param>
    private void Keep(string action, ImmutableArray<KeyChord> chords)
    {
        var at = PendingIndex(action);
        if (at >= 0)
        {
            _pending[at] = new(action, chords);
        }
        else
        {
            _pending.Add(new(action, chords));
        }
    }

    /// <summary>Finds the chords kept for an action not defined yet.</summary>
    /// <param name="action">The action's id.</param>
    /// <returns>The position, or -1.</returns>
    private int PendingIndex(string action)
    {
        for (var i = 0; i < _pending.Count; i++)
        {
            if (string.Equals(_pending[i].Action, action, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
