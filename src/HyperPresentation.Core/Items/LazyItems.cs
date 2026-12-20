// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Items;

/// <summary>
/// Items read a page at a time, the next page only when it is asked for. A list control asks as the person nears the end, so a
/// source of any length, even an endless one, costs no more than what they look at. Use it from the user interface's thread.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[System.Diagnostics.DebuggerDisplay("LazyItems: {Count} items, HasMore={HasMore}")]
public sealed class LazyItems<T> : GrowingItems<T>
{
    /// <summary>The items read at a time when no size is asked for.</summary>
    private const int DefaultPageSize = 64;

    /// <summary>Reads the pages.</summary>
    private readonly IPageReader<T> _reader;

    /// <summary>The items read at a time.</summary>
    private readonly int _pageSize;

    /// <summary>Ends the reading.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The read in progress, or the last one.</summary>
    private Task _loading = Task.CompletedTask;

    /// <summary>Whether reading has ended.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that pulls items from an asynchronous sequence.</summary>
    /// <param name="source">The sequence, such as an <c>async</c> iterator over a file or a query.</param>
    public LazyItems(IAsyncEnumerable<T> source)
        : this(source, DefaultPageSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that pulls items from an asynchronous sequence.</summary>
    /// <param name="source">The sequence, such as an <c>async</c> iterator over a file or a query.</param>
    /// <param name="pageSize">How many items to read at a time.</param>
    public LazyItems(IAsyncEnumerable<T> source, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _reader = new SequencePages<T>(source);
        _pageSize = pageSize;
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that asks for a page at a time, as a web service gives them.</summary>
    /// <param name="read">Reads a page from how many items to skip and how many to take. An empty page is the end.</param>
    public LazyItems(Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read)
        : this(read, DefaultPageSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LazyItems{T}"/> class that asks for a page at a time, as a web service gives them.</summary>
    /// <param name="read">Reads a page from how many items to skip and how many to take. An empty page is the end.</param>
    /// <param name="pageSize">How many items to read at a time.</param>
    public LazyItems(Func<int, int, CancellationToken, ValueTask<IReadOnlyList<T>>> read, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _reader = new AskedPages<T>(read);
        _pageSize = pageSize;
    }

    /// <inheritdoc/>
    public override void LoadMore() => _ = LoadMoreAsync();

    /// <summary>
    /// Reads the next page. A failure does not throw: it is kept in <see cref="GrowingItems{T}.Error"/>, and
    /// <see cref="GrowingItems{T}.HasMore"/> stays set when asking again can work.
    /// </summary>
    /// <returns>A task that ends with the read in progress, or at once when there is nothing to read.</returns>
    public Task LoadMoreAsync()
    {
        if (_isDisposed || IsLoading || !HasMore)
        {
            return _loading;
        }

        IsLoading = true;
        Error = null;
        _loading = ReadPage();
        return _loading;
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
        _stop.Cancel();
        _ = Release(_loading);
    }

    /// <summary>Reads until a page has arrived, adding what there is each time the source makes the reader wait.</summary>
    /// <returns>A task that ends with the page.</returns>
    private async Task ReadPage()
    {
        try
        {
            for (var wanted = _pageSize; wanted > 0 && HasMore;)
            {
                var page = await _reader.Read(Count, wanted, _stop.Token);
                if (_isDisposed)
                {
                    return;
                }

                wanted -= page.Items.Count;
                HasMore = !page.IsLast;
                Append(page.Items);
            }
        }
        catch (OperationCanceledException) when (_isDisposed)
        {
            // Nobody is waiting for the rest of the items.
        }
        catch (Exception error)
        {
            HasMore = _reader.CanRetry && !_isDisposed;
            Error = error;
        }
        finally
        {
            IsLoading = false;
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
