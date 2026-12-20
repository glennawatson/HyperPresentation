// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Items;

/// <summary>Brings items a page at a time.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="reader">Reads the pages.</param>
/// <param name="pageSize">The items to read at a time.</param>
[DebuggerDisplay("PageLoader: {_pageSize} at a time")]
internal sealed class PageLoader<T>(IPageReader<T> reader, int pageSize) : IItemLoader<T>
{
    /// <summary>Reads the pages.</summary>
    private readonly IPageReader<T> _reader = reader;

    /// <summary>The items read at a time.</summary>
    private readonly int _pageSize = pageSize;

    /// <summary>Ends the reading.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The read in progress, or the last one.</summary>
    private Task _reading = Task.CompletedTask;

    /// <inheritdoc/>
    public Task Load(LazyItems<T> items) => _reading = ReadPage(items);

    /// <inheritdoc/>
    public void Dispose()
    {
        _stop.Cancel();
        _ = Release(_reading);
    }

    /// <summary>Reads until a page has arrived, adding what there is each time the source makes the reader wait.</summary>
    /// <param name="items">The list.</param>
    /// <returns>A task that ends with the page.</returns>
    private async Task ReadPage(LazyItems<T> items)
    {
        try
        {
            for (var wanted = _pageSize; wanted > 0 && items.HasMore;)
            {
                var page = await _reader.Read(items.Count, wanted, _stop.Token);
                if (items.IsDisposed)
                {
                    return;
                }

                wanted -= page.Items.Count;
                items.HasMore = !page.IsLast;
                items.Append(page.Items);
            }
        }
        catch (OperationCanceledException) when (items.IsDisposed)
        {
            // Nobody is waiting for the rest of the items.
        }
        catch (Exception error)
        {
            items.HasMore = _reader.CanRetry && !items.IsDisposed;
            items.Error = error;
        }
        finally
        {
            items.IsLoading = false;
        }
    }

    /// <summary>Lets go of the source once the read in progress has let go of it.</summary>
    /// <param name="reading">The read in progress.</param>
    /// <returns>A task that ends when the source is let go.</returns>
    private async Task Release(Task reading)
    {
        await reading;
        await _reader.DisposeAsync();
        _stop.Dispose();
    }
}
