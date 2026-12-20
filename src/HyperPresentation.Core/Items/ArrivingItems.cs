// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Primitives;

namespace HyperPresentation.Core.Items;

/// <summary>
/// Items an observable gives one at a time, such as the results of a search as they are found. It subscribes when the items are
/// first asked for. Items may arrive on any thread: they are added in batches on the thread that asked, so a fast source does not
/// hold up the window.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="source">The observable.</param>
[DebuggerDisplay("ArrivingItems: {Count} items")]
public sealed class ArrivingItems<T>(IObservable<T> source) : GrowingItems<T>
{
    /// <summary>The observable.</summary>
    private readonly IObservable<T> _source = source ?? throw new ArgumentNullException(nameof(source));

    /// <summary>Guards what arrived but is not added yet.</summary>
    private readonly Lock _gate = new();

    /// <summary>The thread the items are added on, or <see langword="null"/> to add them as they arrive.</summary>
    private SynchronizationContext? _context;

    /// <summary>The subscription, or <see langword="null"/> before the items are asked for.</summary>
    private IDisposable? _subscription;

    /// <summary>The items that arrived but are not added yet.</summary>
    private List<T?> _waiting = [];

    /// <summary>Why the observable failed, once it has.</summary>
    private Exception? _failure;

    /// <summary>Whether the observable has ended.</summary>
    private bool _isOver;

    /// <summary>Whether the waiting items are already on their way to be added.</summary>
    private bool _isPosted;

    /// <summary>Whether nobody wants the items any more.</summary>
    private bool _isDisposed;

    /// <inheritdoc/>
    public override void LoadMore()
    {
        if (!HasMore || _isDisposed)
        {
            return;
        }

        // Only the observable decides when the rest come, so there is nothing more to ask for.
        _context = SynchronizationContext.Current;
        IsLoading = true;
        HasMore = false;
        _subscription = _source.SubscribeSafe(Arrive, Finish, () => Finish(null));
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || _isDisposed)
        {
            return;
        }

        _isDisposed = true;
        HasMore = false;
        _subscription?.Dispose();
        IsLoading = false;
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

    /// <summary>Has what is waiting added, on the thread that asked for the items.</summary>
    private void Tell()
    {
        if (_context is not { } context)
        {
            AddWaiting();
            return;
        }

        lock (_gate)
        {
            if (_isPosted)
            {
                return;
            }

            _isPosted = true;
        }

        context.Post(static items => ((ArrivingItems<T>)items!).AddWaiting(), this);
    }

    /// <summary>Adds what is waiting.</summary>
    private void AddWaiting()
    {
        List<T?> added;
        bool isOver;
        lock (_gate)
        {
            added = _waiting;
            _waiting = [];
            isOver = _isOver;
            _isPosted = false;
        }

        if (_isDisposed)
        {
            return;
        }

        Append(added);
        if (!isOver)
        {
            return;
        }

        Error = _failure;
        IsLoading = false;
    }
}
