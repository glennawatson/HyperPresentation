// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// The table that says which chord does which action, for the controls' own commands and the host's actions. A host makes one, defines
/// its actions, loads its default <c>.key.json</c> and the person's overrides, and gives it to the window. Readers on the key path take
/// the current <see cref="Snapshot"/> without a lock; writers take a lock among themselves, build a new snapshot and swap it in. Every
/// member is safe to call from any thread.
/// </summary>
[DebuggerDisplay("KeyBindingRegistry: version {Snapshot.Version}")]
public sealed class KeyBindingRegistry : IDisposable
{
    /// <summary>The most changes kept for undo.</summary>
    private const int HistoryLimit = 64;

    /// <summary>The lock the writers take among themselves; readers never take it.</summary>
    private readonly Lock _gate = new();

    /// <summary>The snapshots before each change, the newest last.</summary>
    private readonly List<KeyBindingSnapshot> _history = [];

    /// <summary>Signals each change.</summary>
    private readonly Signal<KeyBindingChange> _changes = new();

    /// <summary>Signals each time an action is invoked by its keys.</summary>
    private readonly Signal<KeyBinding> _invoked = new();

    /// <summary>The current snapshot; read with <see cref="Volatile.Read{T}(ref readonly T)"/> and replaced only under the lock.</summary>
    private KeyBindingSnapshot _snapshot;

    /// <summary>Initializes a new instance of the <see cref="KeyBindingRegistry"/> class holding the controls' own commands.</summary>
    public KeyBindingRegistry()
    {
        var draft = new KeyBindingDraft(new([], [], 0));
        foreach (var action in ControlKeyActions.All)
        {
            _ = draft.Define(action);
        }

        _snapshot = draft.Build(0);
    }

    /// <summary>Gets the current bindings. Read it once for a lookup and use that snapshot, which never changes.</summary>
    public KeyBindingSnapshot Snapshot => Volatile.Read(in _snapshot);

    /// <summary>Gets the changes, each with the bindings after it.</summary>
    public IObservable<KeyBindingChange> Changes => _changes;

    /// <summary>Gets the bindings of the actions invoked by pressing their keys.</summary>
    public IObservable<KeyBinding> Invoked => _invoked;

    /// <summary>Gets a value indicating whether there is a change to undo.</summary>
    public bool CanUndo
    {
        get
        {
            lock (_gate)
            {
                return _history.Count > 0;
            }
        }
    }

    /// <summary>Defines an action. An action with the same id is replaced and keeps what a person chose for it when that still differs from the new standard chords.</summary>
    /// <param name="action">The action.</param>
    /// <exception cref="ArgumentNullException">The action is <see langword="null"/>.</exception>
    public void Define(KeyAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _ = Commit(KeyBindingChangeKind.Defined, action.Id, false, action, static (draft, state) => draft.Define(state));
    }

    /// <summary>Defines actions.</summary>
    /// <param name="actions">The actions.</param>
    public void Define(ReadOnlySpan<KeyAction> actions)
    {
        foreach (var action in actions)
        {
            Define(action);
        }
    }

    /// <summary>Sets the chords of an action as a person chose them. Chords equal to the standard ones are not kept as a change.</summary>
    /// <param name="id">The action's id.</param>
    /// <param name="chords">The chords; none removes every key from the action.</param>
    /// <returns><see langword="true"/> when the action exists and its chords changed.</returns>
    public bool Set(string id, ReadOnlySpan<KeyChord> chords)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Commit(KeyBindingChangeKind.Changed, id, true, new KeyEdit(id, [.. chords]), static (draft, state) => draft.SetChords(state.Id, state.Chords));
    }

    /// <summary>Gives an action one chord and removes that chord from every other action of its scope, in one change that one undo takes back.</summary>
    /// <param name="id">The action's id.</param>
    /// <param name="chord">The chord.</param>
    /// <returns><see langword="true"/> when the action exists and something changed.</returns>
    public bool Take(string id, KeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Commit(KeyBindingChangeKind.Changed, id, true, new KeyEdit(id, chord.IsEmpty ? [] : [chord]), static (draft, state) => KeyBindingEdits.Take(draft, in state));
    }

    /// <summary>Takes an action back to its standard chords.</summary>
    /// <param name="id">The action's id.</param>
    /// <returns><see langword="true"/> when the action had been changed.</returns>
    public bool Reset(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Commit(KeyBindingChangeKind.Reset, id, true, id, static (draft, state) => draft.Reset(state));
    }

    /// <summary>Takes every action back to its standard chords.</summary>
    /// <returns><see langword="true"/> when anything had been changed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool ResetAll() => Commit(KeyBindingChangeKind.ResetAll, string.Empty, true, 0, static (draft, _) => draft.ResetAll());

    /// <summary>Takes back the last change a person made, or the last reset.</summary>
    /// <returns><see langword="true"/> when there was a change to take back.</returns>
    public bool Undo()
    {
        KeyBindingSnapshot next;
        lock (_gate)
        {
            if (_history.Count == 0)
            {
                return false;
            }

            var back = _history[^1];
            _history.RemoveAt(_history.Count - 1);
            next = new KeyBindingDraft(back).Build(_snapshot.Version + 1);
            Volatile.Write(ref _snapshot, next);
        }

        _changes.OnNext(new(KeyBindingChangeKind.Undone, string.Empty, next));
        return true;
    }

    /// <summary>Applies a host's default file: standard chords and descriptions, and any actions the file defines.</summary>
    /// <param name="file">The file.</param>
    public void ApplyDefaults(KeyBindingFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        _ = Commit(KeyBindingChangeKind.Loaded, string.Empty, false, file, static (draft, state) => Done(draft, state, true));
    }

    /// <summary>Applies a person's override file on top of the defaults. Chords for actions not defined yet are kept until they are.</summary>
    /// <param name="file">The file.</param>
    public void ApplyOverrides(KeyBindingFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        _ = Commit(KeyBindingChangeKind.Loaded, string.Empty, false, file, static (draft, state) => Done(draft, state, false));
    }

    /// <summary>Loads the host's default <c>.key.json</c>, which the host ships. A problem in it is the host's mistake, so it throws.</summary>
    /// <param name="utf8">The UTF-8 bytes of the file.</param>
    /// <exception cref="KeyBindingFormatException">The bytes are not a valid file.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LoadDefaults(ReadOnlySpan<byte> utf8) => ApplyDefaults(KeyBindingJson.Read(utf8));

    /// <summary>Loads the host's default <c>.key.json</c> from a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>A task that ends when the defaults are applied.</returns>
    public async ValueTask LoadDefaultsAsync(Stream stream, CancellationToken cancellationToken) =>
        ApplyDefaults(await KeyBindingJson.ReadAsync(stream, cancellationToken).ConfigureAwait(false));

    /// <summary>Loads the host's default <c>.key.json</c> from a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>A task that ends when the defaults are applied.</returns>
    public async ValueTask LoadDefaultsFileAsync(string path, CancellationToken cancellationToken) =>
        ApplyDefaults(await KeyBindingJson.ReadFileAsync(path, cancellationToken).ConfigureAwait(false));

    /// <summary>Loads a person's overrides. An entry with a problem is skipped and reported, so one typo does not lose the rest.</summary>
    /// <param name="utf8">The UTF-8 bytes of the file.</param>
    /// <returns>The problems found; empty when the file was clean.</returns>
    public ImmutableArray<KeyBindingError> LoadOverrides(ReadOnlySpan<byte> utf8)
    {
        var read = KeyBindingJson.ReadLenient(utf8);
        ApplyOverrides(read.File);
        return read.Errors;
    }

    /// <summary>Loads a person's overrides from a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>The problems found; empty when the file was clean.</returns>
    public async ValueTask<ImmutableArray<KeyBindingError>> LoadOverridesAsync(Stream stream, CancellationToken cancellationToken)
    {
        var read = await KeyBindingJson.ReadLenientAsync(stream, cancellationToken).ConfigureAwait(false);
        ApplyOverrides(read.File);
        return read.Errors;
    }

    /// <summary>Loads a person's overrides from a file. A file that does not exist yet means they have changed nothing.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the load.</param>
    /// <returns>The problems found; empty when the file was clean or missing.</returns>
    public async ValueTask<ImmutableArray<KeyBindingError>> LoadOverridesFileAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        var read = await KeyBindingJson.ReadLenientFileAsync(path, cancellationToken).ConfigureAwait(false);
        ApplyOverrides(read.File);
        return read.Errors;
    }

    /// <summary>Saves a person's overrides to a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the save.</param>
    /// <returns>A task that ends when the bytes are written.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask SaveOverridesAsync(Stream stream, CancellationToken cancellationToken) =>
        KeyBindingJson.WriteAsync(ExportOverrides(), stream, cancellationToken);

    /// <summary>Saves a person's overrides to a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the save.</param>
    /// <returns>A task that ends when the file is written.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask SaveOverridesFileAsync(string path, CancellationToken cancellationToken) =>
        KeyBindingJson.WriteFileAsync(ExportOverrides(), path, cancellationToken);

    /// <summary>Gets the person's changes as a file, which holds only what differs from the standard chords.</summary>
    /// <returns>The file.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public KeyBindingFile ExportOverrides() => new KeyBindingDraft(Snapshot).Overrides();

    /// <summary>Tells observers that an action's keys were pressed.</summary>
    /// <param name="binding">The action's binding.</param>
    public void Invoke(KeyBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        _invoked.OnNext(binding);
    }

    /// <summary>Invokes an action by its id, as a menu item or a button for it would.</summary>
    /// <param name="id">The action's id.</param>
    /// <returns><see langword="true"/> when the action exists.</returns>
    public bool Invoke(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!Snapshot.TryGet(id, out var binding))
        {
            return false;
        }

        _invoked.OnNext(binding);
        return true;
    }

    /// <summary>Completes the signals.</summary>
    public void Dispose()
    {
        _changes.OnCompleted();
        _changes.Dispose();
        _invoked.OnCompleted();
        _invoked.Dispose();
    }

    /// <summary>Applies a file to a draft.</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="file">The file.</param>
    /// <param name="defaults">Whether the file is a host's defaults rather than a person's overrides.</param>
    /// <returns><see langword="true"/>, as loading always counts as a change.</returns>
    private static bool Done(KeyBindingDraft draft, KeyBindingFile file, bool defaults)
    {
        if (defaults)
        {
            draft.ApplyDefaults(file);
        }
        else
        {
            draft.ApplyOverrides(file);
        }

        return true;
    }

    /// <summary>Changes a draft of the bindings and, when it changed, swaps in the snapshot built from it and tells observers.</summary>
    /// <typeparam name="TState">The type of what the change needs.</typeparam>
    /// <param name="kind">The kind of change.</param>
    /// <param name="id">The action that changes, or empty.</param>
    /// <param name="remember">Whether to keep the bindings from before for undo; otherwise undo is cleared.</param>
    /// <param name="state">What the change needs.</param>
    /// <param name="change">The change, which says whether it changed anything.</param>
    /// <returns><see langword="true"/> when something changed.</returns>
    private bool Commit<TState>(KeyBindingChangeKind kind, string id, bool remember, TState state, Func<KeyBindingDraft, TState, bool> change)
    {
        KeyBindingSnapshot next;
        lock (_gate)
        {
            var current = _snapshot;
            var draft = new KeyBindingDraft(current);
            if (!change(draft, state))
            {
                return false;
            }

            next = draft.Build(current.Version + 1);
            Remember(current, remember);
            Volatile.Write(ref _snapshot, next);
        }

        _changes.OnNext(new(kind, id, next));
        return true;
    }

    /// <summary>Keeps a snapshot for undo, or clears undo when the change cannot be undone.</summary>
    /// <param name="before">The snapshot before the change.</param>
    /// <param name="remember">Whether the change can be undone.</param>
    private void Remember(KeyBindingSnapshot before, bool remember)
    {
        if (!remember)
        {
            _history.Clear();
            return;
        }

        if (_history.Count == HistoryLimit)
        {
            _history.RemoveAt(0);
        }

        _history.Add(before);
    }
}
