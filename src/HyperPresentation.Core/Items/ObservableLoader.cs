// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Core.Items;

/// <summary>
/// Brings items as an observable gives them. What arrives between two turns of the thread that asked for the items is added there in one
/// batch; with no such thread, each item is added as it arrives.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="source">The observable.</param>
[DebuggerDisplay("ObservableLoader: {_waiting.Count} waiting")]
internal sealed class ObservableLoader<T>(IObservable<T> source) : IItemLoader<T>, IWorkItem
{
    /// <summary>The observable.</summary>
    private readonly IObservable<T> _source = source;

    /// <summary>Guards what arrived but is not added yet.</summary>
    private readonly Lock _gate = new();

    /// <summary>The list, once items are asked for.</summary>
    private LazyItems<T>? _items;

    /// <summary>Runs the adding on the thread that asked for the items.</summary>
    private ISequencer _sequencer = ImmediateSequencer.Instance;

    /// <summary>The subscription, or <see langword="null"/> before the items are asked for.</summary>
    private IDisposable? _subscription;

    /// <summary>The items that arrived but are not added yet.</summary>
    private List<T?> _waiting = [];

    /// <summary>Why the observable failed, once it has.</summary>
    private Exception? _failure;

    /// <summary>Whether the observable has ended.</summary>
    private bool _isOver;

    /// <summary>Whether the waiting items are already on their way to be added.</summary>
    private bool _isScheduled;

    /// <inheritdoc/>
    public Task Load(LazyItems<T> items)
    {
        _items = items;
        if (SynchronizationContext.Current is { } context)
        {
            _sequencer = new SynchronizationContextSequencer(context);
        }

        // Only the observable decides when the rest come, so there is nothing more to ask for.
        items.HasMore = false;
        _subscription = _source.SubscribeSafe(Arrive, Finish, () => Finish(null));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _subscription?.Dispose();

    /// <summary>Adds what is waiting.</summary>
    public void Execute()
    {
        List<T?> added;
        bool isOver;
        lock (_gate)
        {
            added = _waiting;
            _waiting = [];
            isOver = _isOver;
            _isScheduled = false;
        }

        if (_items is not { IsDisposed: false } items)
        {
            return;
        }

        items.Append(added);
        if (!isOver)
        {
            return;
        }

        items.Error = _failure;
        items.IsLoading = false;
    }

    /// <summary>Keeps an item until the next batch is added.</summary>
    /// <param name="item">The item.</param>
    private void Arrive(T item)
    {
        lock (_gate)
        {
            _waiting.Add(item);
        }

        Tell();
    }

    /// <summary>Keeps the end until the items before it are added.</summary>
    /// <param name="failure">Why it ended early, or <see langword="null"/>.</param>
    private void Finish(Exception? failure)
    {
        lock (_gate)
        {
            _failure = failure;
            _isOver = true;
        }

        Tell();
    }

    /// <summary>Has what is waiting added, unless that is already on its way.</summary>
    private void Tell()
    {
        lock (_gate)
        {
            if (_isScheduled)
            {
                return;
            }

            _isScheduled = true;
        }

        _sequencer.Schedule(this);
    }
}
