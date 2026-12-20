// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Items;

/// <summary>
/// Reads pages from an asynchronous sequence. A slow sequence gives what it has each time it makes the reader wait, so the first
/// items show as soon as they arrive.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="source">The sequence.</param>
[DebuggerDisplay("SequencePages")]
internal sealed class SequencePages<T>(IAsyncEnumerable<T> source) : IPageReader<T>
{
    /// <summary>Walks the sequence, or <see langword="null"/> before the first read.</summary>
    private IAsyncEnumerator<T>? _items;

    /// <summary>The step the last read left for this one to wait for, or <see langword="null"/>.</summary>
    private Task<bool>? _pending;

    /// <inheritdoc/>
    /// <remarks>An asynchronous iterator that threw has ended, and cannot go on from where it was.</remarks>
    public bool CanRetry => false;

    /// <inheritdoc/>
    public async ValueTask<PageRead<T>> Read(int skip, int take, CancellationToken cancellationToken)
    {
        var items = _items ??= source.GetAsyncEnumerator(cancellationToken);
        var page = new List<T>();
        while (page.Count < take)
        {
            var step = _pending ?? items.MoveNextAsync().AsTask();
            if (page.Count > 0 && !step.IsCompleted)
            {
                _pending = step;
                return new(page, false);
            }

            _pending = null;
            if (!await step)
            {
                return new(page, true);
            }

            page.Add(items.Current);
        }

        return new(page, false);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        // An iterator cannot be let go while it works out its next item.
        if (_pending is { } step)
        {
            await ((Task)step).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        if (_items is { } items)
        {
            await items.DisposeAsync();
        }
    }
}
