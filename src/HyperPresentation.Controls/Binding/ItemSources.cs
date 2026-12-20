// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Items;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Turns the streams a view model may give into items a list control reads as the person looks at them: an
/// <see cref="IAsyncEnumerable{T}"/> is pulled a page at a time, and an <see cref="IObservable{T}"/> of items adds each as it arrives.
/// </summary>
public static class ItemSources
{
    /// <summary>Gets items pulled from each asynchronous sequence a binding gives.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="sources">The sequences, or <see langword="null"/> for none.</param>
    /// <returns>The items of each sequence, which whatever shows them ends.</returns>
    public static IObservable<IEnumerable<TItem?>?> Pulled<TItem>(IObservable<IAsyncEnumerable<TItem>?> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        return sources.Select(Pulled);
    }

    /// <summary>Gets items pulled from an asynchronous sequence.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="source">The sequence, or <see langword="null"/> for none.</param>
    /// <returns>The items, which whatever shows them ends.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TItem?>? Pulled<TItem>(IAsyncEnumerable<TItem>? source) =>
        source is null ? null : new OwnedItems<TItem>(new LazyItems<TItem>(source));

    /// <summary>Gets the items each observable a binding gives adds as they arrive.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="sources">The observables, or <see langword="null"/> for none.</param>
    /// <returns>The items of each observable, which whatever shows them ends.</returns>
    public static IObservable<IEnumerable<TItem?>?> Arriving<TItem>(IObservable<IObservable<TItem>?> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        return sources.Select(Arriving);
    }

    /// <summary>Gets the items an observable adds as they arrive.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="source">The observable, or <see langword="null"/> for none.</param>
    /// <returns>The items, which whatever shows them ends.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<TItem?>? Arriving<TItem>(IObservable<TItem>? source) =>
        source is null ? null : new OwnedItems<TItem>(new ArrivingItems<TItem>(source));

    /// <summary>Gets the collection a binding gave, and what to end with it.</summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <param name="collection">The collection, or <see langword="null"/>.</param>
    /// <param name="onError">Takes why a stream the binding made items from failed, or <see langword="null"/>.</param>
    /// <returns>The collection to show, and what to end.</returns>
    internal static OpenedItems<TItem> Open<TItem>(IEnumerable<TItem?>? collection, Action<Exception>? onError)
    {
        if (collection is not OwnedItems<TItem> { Items: var items })
        {
            return new(collection, null);
        }

        items.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(GrowingItems<>.Error) && items.Error is { } error)
            {
                onError?.Invoke(error);
            }
        };
        return new(items, items);
    }
}
