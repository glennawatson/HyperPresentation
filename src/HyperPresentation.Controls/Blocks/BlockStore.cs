// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Blocks;

/// <summary>
/// The groups of blocks a list has in hand. The UI thread asks for the groups near the screen; each is loaded once, off the UI
/// thread, and is taken in on the next frame. A group that scrolls out of reach is cancelled, and the oldest are let go past a few.
/// </summary>
[DebuggerDisplay("BlockStore: {_loaded.Count} loaded, {_pending.Count} loading")]
public sealed class BlockStore : IDisposable
{
    /// <summary>The most groups kept once they are loaded.</summary>
    private const int MostGroups = 8;

    /// <summary>How many groups beyond the screen are asked for, so the next scroll finds them ready.</summary>
    private const int Margin = 1;

    /// <summary>Protects the arrivals, which workers add and the UI thread takes.</summary>
    private readonly Lock _gate = new();

    /// <summary>The groups workers have finished.</summary>
    private readonly List<BlockArrival> _arrived = [];

    /// <summary>The arrivals the UI thread is taking in, kept to avoid a list each frame.</summary>
    private readonly List<BlockArrival> _taking = [];

    /// <summary>The groups loaded, by number.</summary>
    private readonly Dictionary<int, TextBlock[]> _loaded = [];

    /// <summary>The groups being loaded, with what cancels each.</summary>
    private readonly Dictionary<int, CancellationTokenSource> _pending = [];

    /// <summary>The groups being cancelled, kept to avoid a list each frame.</summary>
    private readonly List<int> _cancelling = [];

    /// <summary>The groups whose load failed, which are not asked for again until the source changes.</summary>
    private readonly HashSet<int> _failed = [];

    /// <summary>The loaded groups a change reached, shown as they were until they are loaded again.</summary>
    private readonly HashSet<int> _stale = [];

    /// <summary>What a worker calls when a group arrives, so a frame is drawn.</summary>
    private readonly Action _wake;

    /// <summary>What a source that changes has reported, one for each source, so a late report to an earlier one goes nowhere.</summary>
    private SourceWatch? _watch;

    /// <summary>The source the groups come from.</summary>
    private IBlockSource? _source;

    /// <summary>Counts sources, so a group asked of an earlier one is told apart.</summary>
    private int _generation;

    /// <summary>Initializes a new instance of the <see cref="BlockStore"/> class.</summary>
    /// <param name="wake">What a worker calls when a group arrives; it asks for a frame and is safe to call from any thread.</param>
    public BlockStore(Action wake)
    {
        ArgumentNullException.ThrowIfNull(wake);
        _wake = wake;
    }

    /// <summary>Gets the number of blocks, read when the source was set and at each change taken in.</summary>
    public int Count { get; private set; }

    /// <summary>Gets how many blocks a group holds, at least one.</summary>
    public int GroupSize { get; private set; } = 1;

    /// <summary>Gets the loaded groups, which the list measures when its width changes.</summary>
    public IReadOnlyDictionary<int, TextBlock[]> Loaded => _loaded;

    /// <summary>Gets the number of groups loading.</summary>
    public int Loading => _pending.Count;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Reset(null);

    /// <summary>Changes the source, cancelling what the last was asked for and forgetting what it gave.</summary>
    /// <param name="source">The new source, or <see langword="null"/> for none.</param>
    public void Reset(IBlockSource? source)
    {
        foreach (var pending in _pending.Values)
        {
            pending.Cancel();
            pending.Dispose();
        }

        _pending.Clear();
        _loaded.Clear();
        _failed.Clear();
        _stale.Clear();
        _watch?.Subscription!.Dispose();
        _watch = null;
        lock (_gate)
        {
            _arrived.Clear();
        }

        _generation++;
        _source = source;

        // Watched before the count is read, so a change in between is taken in rather than lost.
        if (source is IChangingBlockSource changing)
        {
            var watch = new SourceWatch();
            _watch = watch;
            watch.Subscription = changing.Changes.SubscribeSafe(change => Note(watch, change), failure => Stopped(watch, failure));
        }

        Count = Math.Max(0, source?.Count ?? 0);
        GroupSize = Math.Max(1, source?.GroupSize ?? 1);
    }

    /// <summary>
    /// Takes in what a changing source has reported: the number of blocks, and the groups to load again. A loaded group a change
    /// reaches stays in hand, so it is shown until the new one arrives.
    /// </summary>
    /// <param name="logger">Where a source that stopped reporting is logged.</param>
    /// <param name="change">The change, its first block and count brought into range.</param>
    /// <returns><see langword="true"/> when there was one.</returns>
    public bool TryTakeChange(ILogger logger, out BlockChange change)
    {
        ArgumentNullException.ThrowIfNull(logger);
        BlockChange? changed = null;
        Exception? failure = null;
        if (_watch is { } watch)
        {
            lock (_gate)
            {
                changed = watch.Changed;
                failure = watch.Failure;
                watch.Changed = null;
                watch.Failure = null;
            }
        }

        if (failure is not null)
        {
            LogMessages.Failed(logger, failure, "Watching a source of blocks");
        }

        if (changed is not { } reported)
        {
            change = default;
            return false;
        }

        var count = Math.Max(0, reported.Count);
        change = new(Math.Clamp(reported.First, 0, Math.Min(Count, count)), count);
        Count = count;
        Outdate(change.First / GroupSize);
        return true;
    }

    /// <summary>Gets a block, once its group is loaded.</summary>
    /// <param name="index">The block's number.</param>
    /// <returns>The block, or <see langword="null"/> while its group is not in hand.</returns>
    public TextBlock? Get(int index)
    {
        if (index < 0 || !_loaded.TryGetValue(index / GroupSize, out var blocks))
        {
            return null;
        }

        var at = index % GroupSize;
        return at < blocks.Length ? blocks[at] : null;
    }

    /// <summary>Asks for the groups from the screen and a margin beyond, cancels those out of reach, and lets go of old groups.</summary>
    /// <param name="first">The first block on the screen.</param>
    /// <param name="last">The last block on the screen.</param>
    /// <param name="evicted">Receives the groups let go.</param>
    public void Want(int first, int last, List<int> evicted)
    {
        ArgumentNullException.ThrowIfNull(evicted);
        if (_source is not { } source || Count == 0)
        {
            return;
        }

        var groups = ((Count - 1) / GroupSize) + 1;
        var from = Math.Clamp((first / GroupSize) - Margin, 0, groups - 1);
        var to = Math.Clamp((last / GroupSize) + Margin, from, groups - 1);
        CancelOutside(from, to);
        Evict(from, to, evicted);
        for (var group = from; group <= to; group++)
        {
            Start(source, group);
        }
    }

    /// <summary>Takes in the groups workers have finished.</summary>
    /// <param name="arrived">Receives the numbers of the groups that were loaded.</param>
    /// <param name="logger">Where a failed load is reported.</param>
    public void Drain(List<int> arrived, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(arrived);
        ArgumentNullException.ThrowIfNull(logger);
        lock (_gate)
        {
            _taking.AddRange(_arrived);
            _arrived.Clear();
        }

        foreach (var arrival in _taking)
        {
            Take(arrival, arrived, logger);
        }

        _taking.Clear();
    }

    /// <summary>Gets whether a group needs no load: it is in hand and current, loading or failed.</summary>
    /// <param name="group">The group's number.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private bool IsSettled(int group) =>
        _pending.ContainsKey(group) || _failed.Contains(group) || (_loaded.ContainsKey(group) && !_stale.Contains(group));

    /// <summary>Records a change a source reported, from any thread, and asks for a frame.</summary>
    /// <param name="watch">The watch of the source that reported it.</param>
    /// <param name="change">The change.</param>
    private void Note(SourceWatch watch, BlockChange change)
    {
        lock (_gate)
        {
            watch.Changed = watch.Changed is { } before ? new(Math.Min(before.First, change.First), change.Count) : change;
        }

        _wake();
    }

    /// <summary>Records why a source stopped reporting changes.</summary>
    /// <param name="watch">The watch of the source that stopped.</param>
    /// <param name="failure">The error.</param>
    private void Stopped(SourceWatch watch, Exception failure)
    {
        lock (_gate)
        {
            watch.Failure = failure;
        }

        _wake();
    }

    /// <summary>Gives up what a change reached: loads in flight and past failures from a group on, and marks the loaded groups.</summary>
    /// <param name="from">The first group the change reaches.</param>
    private void Outdate(int from)
    {
        CancelOutside(0, from - 1);
        _ = _failed.RemoveWhere(group => group >= from);
        foreach (var group in _loaded.Keys)
        {
            if (group >= from)
            {
                _ = _stale.Add(group);
            }
        }
    }

    /// <summary>Takes in one arrival, unless its source has been replaced.</summary>
    /// <param name="arrival">The arrival.</param>
    /// <param name="arrived">Receives the group's number when it loaded.</param>
    /// <param name="logger">Where a failed load is reported.</param>
    private void Take(BlockArrival arrival, List<int> arrived, ILogger logger)
    {
        if (arrival.Generation != _generation || arrival.Wanted.IsCancellationRequested || !_pending.Remove(arrival.Group, out var pending))
        {
            return;
        }

        pending.Dispose();
        if (arrival.Failure is { } failure)
        {
            _ = _failed.Add(arrival.Group);
            LogMessages.Failed(logger, failure, "Loading a group of blocks");
            return;
        }

        _ = _stale.Remove(arrival.Group);
        _loaded[arrival.Group] = arrival.Blocks;
        arrived.Add(arrival.Group);
    }

    /// <summary>Cancels the groups loading outside a range.</summary>
    /// <param name="from">The first group wanted.</param>
    /// <param name="to">The last group wanted.</param>
    private void CancelOutside(int from, int to)
    {
        foreach (var group in _pending.Keys)
        {
            if (group < from || group > to)
            {
                _cancelling.Add(group);
            }
        }

        foreach (var group in _cancelling)
        {
            var pending = _pending[group];
            _ = _pending.Remove(group);
            pending.Cancel();
            pending.Dispose();
        }

        _cancelling.Clear();
    }

    /// <summary>Lets go of the groups furthest from a range while more than the most are held.</summary>
    /// <param name="from">The first group wanted.</param>
    /// <param name="to">The last group wanted.</param>
    /// <param name="evicted">Receives the groups let go.</param>
    private void Evict(int from, int to, List<int> evicted)
    {
        while (_loaded.Count > MostGroups)
        {
            var furthest = -1;
            var distance = 0;
            foreach (var group in _loaded.Keys)
            {
                var away = group < from ? from - group : group - to;
                if (away <= distance)
                {
                    continue;
                }

                distance = away;
                furthest = group;
            }

            if (furthest < 0)
            {
                return;
            }

            _ = _loaded.Remove(furthest);
            _ = _stale.Remove(furthest);
            evicted.Add(furthest);
        }
    }

    /// <summary>Starts loading a group unless it is in hand, loading or failed.</summary>
    /// <param name="source">The source.</param>
    /// <param name="group">The group's number.</param>
    private void Start(IBlockSource source, int group)
    {
        if (IsSettled(group))
        {
            return;
        }

        var cancel = new CancellationTokenSource();
        _pending.Add(group, cancel);
        _ = Load(source, group, _generation, cancel.Token);
    }

    /// <summary>Loads a group off the UI thread and leaves it for the next frame.</summary>
    /// <param name="source">The source.</param>
    /// <param name="group">The group's number.</param>
    /// <param name="generation">The source's generation.</param>
    /// <param name="cancellationToken">Cancelled when the group is no longer wanted.</param>
    /// <returns>A task that ends once the group is left.</returns>
    private async Task Load(IBlockSource source, int group, int generation, CancellationToken cancellationToken)
    {
        BlockArrival arrival;
        try
        {
            var blocks = await source.LoadAsync(group, cancellationToken).ConfigureAwait(false);
            arrival = new(group, generation, [.. blocks], null) { Wanted = cancellationToken };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            arrival = new(group, generation, [], failure) { Wanted = cancellationToken };
        }

        lock (_gate)
        {
            _arrived.Add(arrival);
        }

        _wake();
    }

    /// <summary>What one changing source has reported and not yet had taken in.</summary>
    private sealed class SourceWatch
    {
        /// <summary>Gets or sets the subscription.</summary>
        internal IDisposable? Subscription { get; set; }

        /// <summary>Gets or sets the changes reported, as one.</summary>
        internal BlockChange? Changed { get; set; }

        /// <summary>Gets or sets why the source stopped reporting.</summary>
        internal Exception? Failure { get; set; }
    }
}
