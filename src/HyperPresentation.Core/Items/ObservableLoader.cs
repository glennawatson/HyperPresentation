// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Core.Items;

/// <summary>
/// Brings items as an observable gives them. What arrives within a frame is added in one batch on the thread that asked for the items;
/// with no such thread, each item is added as it arrives.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="source">The observable.</param>
[DebuggerDisplay("ObservableLoader: Source = {_source}")]
internal sealed class ObservableLoader<T>(IObservable<T> source) : IItemLoader<T>
{
    /// <summary>How long items are gathered before they are added: about one frame.</summary>
    private const int BatchMilliseconds = 16;

    /// <summary>The observable.</summary>
    private readonly IObservable<T> _source = source;

    /// <summary>The subscription, or <see langword="null"/> before the items are asked for.</summary>
    private IDisposable? _subscription;

    /// <inheritdoc/>
    public Task Load(LazyItems<T> items)
    {
        // Only the observable decides when the rest come, so there is nothing more to ask for.
        items.HasMore = false;
        Exception? failure = null;

        // A failing observable ends the batches normally, as a batch under way is lost with an error but kept at an end.
        var ending = new RecoverSignal<T, Exception>(
            _source,
            error =>
            {
                failure = error;
                return ImmutableEmptySignal<T>.Instance;
            });
        _subscription = Batches(ending).SubscribeSafe(
            batch => items.Append(batch.AsReadOnly()),
            error => Finish(items, error),
            () => Finish(items, failure));
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _subscription?.Dispose();

    /// <summary>Gathers items into batches for the thread that asks.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The batches, on that thread when it has a synchronization context.</returns>
    private static IObservable<IList<T>> Batches(IObservable<T> items)
    {
        if (SynchronizationContext.Current is not { } context)
        {
            return new BufferSignal<T>(items, TimeSpan.Zero);
        }

        var sequencer = new SynchronizationContextSequencer(context);
        return new WitnessOnSignal<IList<T>>(new BufferSignal<T>(items, TimeSpan.FromMilliseconds(BatchMilliseconds), sequencer), sequencer);
    }

    /// <summary>Says no more items come.</summary>
    /// <param name="items">The list.</param>
    /// <param name="failure">Why they ended early, or <see langword="null"/>.</param>
    private static void Finish(LazyItems<T> items, Exception? failure)
    {
        items.Error = failure;
        items.IsLoading = false;
    }
}
