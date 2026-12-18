// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// Runs every page rasterisation on a single dedicated thread, highest priority first. Requests that became stale
/// (their client advanced its generation without re-requesting them) are dropped before any work is done. Results are
/// handed back through <see cref="TryTakeCompleted"/>, and <see cref="Completed"/> emits once per batch so the UI can
/// drain them on its own thread.
/// </summary>
[DebuggerDisplay("RenderScheduler: Queue {QueueLength}")]
public sealed class RenderScheduler : IDisposable
{
    /// <summary>The bit position of the priority within the queue ordering key.</summary>
    private const int PriorityShift = 48;

    /// <summary>The divisor that leaves half the processors to the rest of the app.</summary>
    private const int HalfTheProcessors = 2;

    /// <summary>The most render threads used by default. More add little once the tiles of a view are shared out.</summary>
    private const int MostWorkers = 4;

    /// <summary>The number of pending tiles the map holds before it grows.</summary>
    private const int InitialPendingCapacity = 8;

    /// <summary>Guards the queue and pending map.</summary>
    private readonly Lock _gate = new();

    /// <summary>The work queue, ordered by priority then arrival.</summary>
    private readonly RequestQueue _queue = new();

    /// <summary>Keys that are queued or rendered but not yet taken, mapped to the latest request for them; sized for a typical burst so it makes no table while rendering.</summary>
    private readonly Dictionary<TileKey, PendingTile> _pending = [with(InitialPendingCapacity)];

    /// <summary>The epoch at which each document's content last changed; tiles rendered before it are discarded.</summary>
    private readonly Dictionary<int, long> _invalidated = [];

    /// <summary>Completed renders waiting for the UI.</summary>
    private readonly ConcurrentQueue<FinishedTile> _finished = new();

    /// <summary>Emits on the render thread when finished tiles are waiting.</summary>
    private readonly Signal<RxVoid> _completed = new();

    /// <summary>Emits when something on screen is requested, so background preparation can stand aside.</summary>
    private readonly Signal<RxVoid> _visibleRequested = new();

    /// <summary>Wakes the render thread.</summary>
    private readonly SemaphoreSlim _signal = new(0);

    /// <summary>Creates surfaces.</summary>
    private readonly IRenderSurfaceFactory _surfaceFactory;

    /// <summary>Lets one render thread at a time tell the UI that tiles are waiting.</summary>
    private readonly Lock _notifyGate = new();

    /// <summary>Cancels the render thread.</summary>
    private readonly CancellationTokenSource _shutdown = new();

    /// <summary>The number of render threads.</summary>
    private readonly int _workers;

    /// <summary>The render threads still running, and one for the dispose. The last to let go releases what they share.</summary>
    private int _liveWorkers;

    /// <summary>Monotonic counter preserving FIFO order within a priority.</summary>
    private long _sequence;

    /// <summary>Counts content invalidations; each render records the value it started under.</summary>
    private long _epoch;

    /// <summary>The number of pending tiles whose latest request is visible work; written under the gate, read without it.</summary>
    private int _visibleCount;

    /// <summary>1 while a completion notification is outstanding.</summary>
    private int _notificationPending;

    /// <summary>1 once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="RenderScheduler"/> class.</summary>
    /// <param name="surfaceFactory">Creates output surfaces on the render thread.</param>
    public RenderScheduler(IRenderSurfaceFactory surfaceFactory)
        : this(surfaceFactory, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RenderScheduler"/> class that renders on several threads at once.</summary>
    /// <param name="surfaceFactory">Creates output surfaces on the render threads.</param>
    /// <param name="workers">The number of render threads. Tiles of one document render side by side, which the document types allow.</param>
    public RenderScheduler(IRenderSurfaceFactory surfaceFactory, [Range(1, int.MaxValue)] int workers)
    {
        ArgumentNullException.ThrowIfNull(surfaceFactory);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workers);
        _surfaceFactory = surfaceFactory;
        Completed = new(_completed);
        VisibleWorkRequested = new(_visibleRequested);

        // The dispose holds the shared resources as well as each thread, so whichever lets go last releases them, once.
        _workers = workers;
        _liveWorkers = workers + 1;
        for (var i = 0; i < workers; i++)
        {
            new Thread(Run) { IsBackground = true, Name = "HyperPresentation render" }.Start();
        }
    }

    /// <summary>Gets the number of render threads that suits this machine: half its processors, at least one and at most four, so rendering never takes every core.</summary>
    public static int DefaultWorkers => Math.Clamp(Environment.ProcessorCount / HalfTheProcessors, 1, MostWorkers);

    /// <summary>Gets the logger failures are reported to; nothing is written unless one is given.</summary>
    public ILogger Logger
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = NullLogger.Instance;

    /// <summary>
    /// Gets notifications, raised on the render thread, that finished tiles are waiting to be taken with
    /// <see cref="TryTakeCompleted"/>. Bursts are coalesced: one notification covers every tile finished before the next
    /// drain starts.
    /// </summary>
    public AsObservableSignal<RxVoid> Completed { get; }

    /// <summary>
    /// Gets notifications, raised on the requesting thread, each time a visible tile or visible preview is requested, even when
    /// it merges with work already queued. Background preparation cancels what it is doing when one arrives.
    /// </summary>
    public AsObservableSignal<RxVoid> VisibleWorkRequested { get; }

    /// <summary>Gets the token that cancels when this scheduler stops.</summary>
    public CancellationToken ShutdownToken => _shutdown.Token;

    /// <summary>Gets the number of queued requests, including stale ones not yet discarded.</summary>
    public int QueueLength
    {
        get
        {
            lock (_gate)
            {
                return _queue.Count;
            }
        }
    }

    /// <summary>
    /// Gets whether a request for something on screen, a visible tile or a visible preview, is queued or rendering. Background
    /// preparation uses it to stand aside.
    /// </summary>
    public bool HasVisibleWork => Volatile.Read(ref _visibleCount) > 0;

    /// <summary>Gets whether no requests are queued or currently rendering.</summary>
    public bool IsIdle
    {
        get
        {
            lock (_gate)
            {
                return _queue.Count == 0 && _pending.Count == 0;
            }
        }
    }

    /// <summary>
    /// Raises a signal, refusing as the owner when it has been released. The last render thread releases it after a dispose,
    /// which can come between a request's check and its signal.
    /// </summary>
    /// <param name="signal">The signal.</param>
    /// <param name="owner">The object a refusal names.</param>
    /// <exception cref="ObjectDisposedException">The signal was released.</exception>
    public static void Raise(Signal<RxVoid> signal, object owner)
    {
        try
        {
            signal.OnNext(RxVoid.Default);
        }
        catch (ObjectDisposedException)
        {
            throw new ObjectDisposedException(owner.GetType().FullName);
        }
    }

    /// <summary>
    /// Releases a semaphore that may already be disposed: the last render thread disposes it after a dispose, which can come
    /// between a request's check and its wake, and that request is dropped as one after the dispose would be.
    /// </summary>
    /// <param name="signal">The semaphore.</param>
    /// <param name="count">The number of entries to release.</param>
    /// <returns><see langword="true"/> when released.</returns>
    public static bool TryRelease(SemaphoreSlim signal, int count)
    {
        try
        {
            _ = signal.Release(count);
            return true;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Queues a render. When the tile is already pending, the newer request replaces it, so the render uses the latest
    /// document, generation and tone; a changed priority queues it again so its rank follows the latest request.
    /// A render already running for the same client and document carries on and is delivered to the newer generation.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns><see langword="true"/> when a new job was queued.</returns>
    public bool Request(in RenderRequest request)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (request.CancellationToken.IsCancellationRequested)
        {
            return false;
        }

        if (request.Priority <= RenderPriority.Visible)
        {
            SignalVisibleWork();
        }

        return EnqueueRequest(request);
    }

    /// <summary>
    /// Queues the renders of one frame under a single lock, with the same merging as <see cref="Request"/>.
    /// Visible work is announced once for the whole batch rather than once per request.
    /// </summary>
    /// <param name="requests">The requests.</param>
    /// <returns>The number of new jobs queued.</returns>
    public int RequestBatch(ReadOnlySpan<RenderRequest> requests)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var visible = false;
        var queued = 0;
        lock (_gate)
        {
            foreach (ref readonly var request in requests)
            {
                if (request.CancellationToken.IsCancellationRequested)
                {
                    continue;
                }

                visible |= request.Priority <= RenderPriority.Visible;
                if (TryEnqueueLocked(request))
                {
                    queued++;
                }
            }
        }

        if (visible)
        {
            SignalVisibleWork();
        }

        return queued > 0 && WakeRenderThread(queued) ? queued : 0;
    }

    /// <summary>
    /// Marks a document's content as changed: tiles of it that are rendering or waiting to be taken are discarded, and
    /// requests for them are no longer merged with the old work.
    /// </summary>
    /// <param name="sourceId">The document identifier.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Invalidate(int sourceId) => Invalidate(sourceId, sourceId);

    /// <summary>Marks two documents' content as changed in one pass; see <see cref="Invalidate(int)"/>.</summary>
    /// <param name="firstDocumentId">The first document identifier.</param>
    /// <param name="secondDocumentId">The second document identifier.</param>
    public void Invalidate(int firstDocumentId, int secondDocumentId)
    {
        lock (_gate)
        {
            _epoch++;
            _invalidated[firstDocumentId] = _epoch;
            _invalidated[secondDocumentId] = _epoch;
            foreach (var (key, pending) in _pending)
            {
                if (key.SourceId != firstDocumentId && key.SourceId != secondDocumentId)
                {
                    continue;
                }

                if (pending.Started)
                {
                    RemovePending(key);
                    continue;
                }

                // Work that has not started renders the new content, once its sheet is made ready again.
                CollectionsMarshal.GetValueRefOrNullRef(_pending, key) = pending with { PreparedBy = null };
            }
        }
    }

    /// <summary>Determines whether a tile is queued or awaiting collection.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when pending.</returns>
    public bool IsPending(in TileKey key)
    {
        lock (_gate)
        {
            return _pending.ContainsKey(key);
        }
    }

    /// <summary>Takes one completed tile. Call repeatedly from the UI thread after the completion callback fires.</summary>
    /// <param name="tile">The completed tile; the caller owns its surface.</param>
    /// <returns><see langword="true"/> when a tile was taken.</returns>
    public bool TryTakeCompleted(out RenderedTile tile)
    {
        // Clear the flag first so a render finishing during the drain raises a fresh notification.
        _ = Interlocked.Exchange(ref _notificationPending, 0);
        while (_finished.TryDequeue(out var finished))
        {
            if (TryRelease(finished))
            {
                tile = finished.Tile;
                return true;
            }

            finished.Tile.Surface.Dispose();
        }

        tile = default;
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _shutdown.Cancel();

        // A permit each wakes the threads to find the token cancelled. Cancelling their wait instead would end each with an
        // exception, and building one takes a lock the whole process shares: many schedulers closing at once would queue on it
        // and hold up every other thread that raises an error, the render threads of the schedulers still running among them.
        _ = _signal.Release(_workers);
        Leave();
    }

    /// <summary>Renders a request into a surface.</summary>
    /// <param name="target">The locked surface.</param>
    /// <param name="job">The request and the scheduler that tells whether its result is still wanted.</param>
    /// <returns><see langword="true"/> when rendered.</returns>
    private static bool RenderInto(RenderTarget target, in RenderJob job)
    {
        var request = job.Request;
        request.CancellationToken.ThrowIfCancellationRequested();
        if (!request.Source.Render(request.Render, target))
        {
            return false;
        }

        request.CancellationToken.ThrowIfCancellationRequested();

        // A tile the client no longer wants is dropped when it is taken, so toning its pixels would be wasted work.
        if (!job.Scheduler.IsResultUnwanted(request.Key))
        {
            request.Tone.Apply(target);
        }

        return true;
    }

    /// <summary>Checks whether a request asks for exactly what the pending tile already holds.</summary>
    /// <param name="latest">The pending tile's latest request.</param>
    /// <param name="request">The new request.</param>
    /// <returns>Whether storing the new request would change nothing.</returns>
    private static bool IsUnchanged(in RenderRequest latest, in RenderRequest request) =>
        latest.Generation == request.Generation
        && latest.Priority == request.Priority
        && latest.CancellationToken == request.CancellationToken
        && ReferenceEquals(latest.Client, request.Client)
        && ReferenceEquals(latest.Source, request.Source)
        && ReferenceEquals(latest.Tone, request.Tone)
        && latest.Width == request.Width
        && latest.Height == request.Height
        && latest.Render == request.Render;

    /// <summary>Checks whether a request for a pending tile needs a new queue entry rather than a merge into the pending one.</summary>
    /// <param name="pending">The pending tile.</param>
    /// <param name="request">The new request.</param>
    /// <returns>Whether a new entry is needed.</returns>
    private static bool NeedsNewEntry(in PendingTile pending, in RenderRequest request)
    {
        // A queued tile asked for again at a different priority gets a fresh queue entry, so its rank follows the
        // latest request: a promotion does not wait behind prefetch work, and a demotion does not keep its old rank.
        // For a started tile, the key fixes the page, scale, rotation, tone and tile, so a running render for the same
        // client and document already makes the pixels a newer generation wants. Restarting it would discard every
        // tile that takes longer than a frame while the view keeps scrolling.
        return pending.Started
            ? !ReferenceEquals(request.Client, pending.Latest.Client) || !ReferenceEquals(request.Source, pending.Latest.Source)
            : request.Priority != pending.Latest.Priority;
    }

    /// <summary>Determines whether an exception from rendering one tile may be dropped with that tile.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="false"/> for exceptions that mean the process is failing.</returns>
    private static bool IsRecoverable(Exception exception) =>
        exception is not (OutOfMemoryException or AccessViolationException);

    /// <summary>Applies the change of a pending tile's latest priority to the count of visible tiles; call with the gate held.</summary>
    /// <param name="before">The priority before the change, or <see langword="null"/> when the tile was not pending.</param>
    /// <param name="after">The priority after the change, or <see langword="null"/> when the tile is no longer pending.</param>
    private void CountVisible(RenderPriority? before, RenderPriority? after)
    {
        var delta = (after <= RenderPriority.Visible ? 1 : 0) - (before <= RenderPriority.Visible ? 1 : 0);
        if (delta != 0)
        {
            Volatile.Write(ref _visibleCount, _visibleCount + delta);
        }
    }

    /// <summary>Removes a key from the pending map, keeping the visible count in step; call with the gate held.</summary>
    /// <param name="key">The key.</param>
    private void RemovePending(in TileKey key)
    {
        if (_pending.Remove(key, out var removed))
        {
            CountVisible(removed.Latest.Priority, null);
        }
    }

    /// <summary>Tells background preparation that something on screen needs drawing.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void SignalVisibleWork() => Raise(_visibleRequested, this);

    /// <summary>Checks whether the render of a key would be discarded when it finishes, so its pixels need no finishing work.</summary>
    /// <param name="key">The tile key.</param>
    /// <returns>Whether the latest request for the key is cancelled or from an older generation, or the key is no longer pending.</returns>
    private bool IsResultUnwanted(in TileKey key)
    {
        lock (_gate)
        {
            if (!_pending.TryGetValue(key, out var pending))
            {
                return true;
            }

            var latest = pending.Latest;
            return IsWorkCancelled(latest) || latest.Generation != latest.Client.Generation;
        }
    }

    /// <summary>Queues an active request, preserving latest-client coalescing.</summary>
    /// <param name="request">The active request.</param>
    /// <returns>Whether a queue entry was added.</returns>
    private bool EnqueueRequest(in RenderRequest request)
    {
        bool queued;
        lock (_gate)
        {
            queued = TryEnqueueLocked(request);
        }

        return queued && WakeRenderThread(1);
    }

    /// <summary>Merges a request into the pending map or queues a new entry for it; call with the gate held.</summary>
    /// <param name="request">The active request.</param>
    /// <returns>Whether a queue entry was added.</returns>
    private bool TryEnqueueLocked(in RenderRequest request)
    {
        ref var pending = ref CollectionsMarshal.GetValueRefOrAddDefault(_pending, request.Key, out var exists);
        if (!exists)
        {
            QueueNewEntry(ref pending, request, null);
            return true;
        }

        if (IsUnchanged(pending.Latest, request))
        {
            // The common repaint asks again for what is already pending; there is nothing to record.
            return false;
        }

        var oldPriority = pending.Latest.Priority;
        if (NeedsNewEntry(pending, request))
        {
            QueueNewEntry(ref pending, request, oldPriority);
            return true;
        }

        CountVisible(oldPriority, request.Priority);
        pending = pending with { Latest = request };
        return false;
    }

    /// <summary>Replaces a key's pending tile with a not yet started one and queues an entry carrying its stamp; call with the gate held.</summary>
    /// <param name="pending">The pending slot of the key.</param>
    /// <param name="request">The request.</param>
    /// <param name="oldPriority">The priority of the tile being replaced, or <see langword="null"/> when there was none.</param>
    private void QueueNewEntry(ref PendingTile pending, in RenderRequest request, RenderPriority? oldPriority)
    {
        var stamp = NextStamp(request.Priority);
        CountVisible(oldPriority, request.Priority);

        // What made the sheet ready stays known, so a new entry for the tile does not wait for the sheet again.
        pending = new(request, Started: false, Epoch: 0, Stamp: stamp) { PreparedBy = pending.PreparedBy };
        _queue.Enqueue(new(request.Key, stamp));
    }

    /// <summary>Makes the queue ordering key of a new entry: its priority, then the order it arrived in; call with the gate held.</summary>
    /// <param name="priority">The priority.</param>
    /// <returns>The key.</returns>
    private long NextStamp(RenderPriority priority)
    {
        var sequence = _sequence;
        _sequence = sequence + 1;
        return ((long)priority << PriorityShift) | sequence;
    }

    /// <summary>
    /// Wakes the render thread for queued requests. A request after <see cref="Dispose"/> is dropped by the flag; one that races
    /// with it finds the semaphore gone, which the last render thread disposes, and is dropped the same way.
    /// </summary>
    /// <param name="count">The number of queue entries added.</param>
    /// <returns><see langword="true"/> when the render thread was woken.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool WakeRenderThread(int count) => Volatile.Read(ref _disposed) == 0 && TryRelease(_signal, count);

    /// <summary>Uses the tab token when present and the scheduler token otherwise.</summary>
    /// <param name="request">The render request.</param>
    /// <returns>The token that cancels this request.</returns>
    private CancellationToken WorkToken(in RenderRequest request) =>
        request.CancellationToken.CanBeCanceled ? request.CancellationToken : _shutdown.Token;

    /// <summary>
    /// Checks whether a request became unusable while its render was running. A newer generation is checked when the
    /// tile is taken, because the client may request the running tile again in the meantime.
    /// </summary>
    /// <param name="request">The request being rendered.</param>
    /// <returns>Whether the work must be discarded.</returns>
    private bool IsWorkCancelled(in RenderRequest request) =>
        Volatile.Read(ref _disposed) != 0 || request.CancellationToken.IsCancellationRequested || request.Source.IsDisposed;

    /// <summary>Checks whether a finished tile is no longer wanted by its client or shows content changed since.</summary>
    /// <param name="latest">The latest request for the tile.</param>
    /// <param name="key">The tile key.</param>
    /// <param name="epoch">The epoch the render started under.</param>
    /// <returns>Whether the result must be discarded.</returns>
    private bool IsFinishedStale(in RenderRequest latest, in TileKey key, long epoch) =>
        IsWorkCancelled(latest) || latest.Generation != latest.Client.Generation || IsInvalidated(key, epoch);

    /// <summary>The render thread loop.</summary>
    private void Run()
    {
        try
        {
            var token = _shutdown.Token;
            while (true)
            {
                // The dispose releases a permit for every thread, so the wait ends without a token.
                _signal.Wait(CancellationToken.None);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                if (!TryDequeue(out var next))
                {
                    continue;
                }

                if (!next.Prepared && !PreparedAtOnce(next, token))
                {
                    continue;
                }

                if (!Execute(next.Request, next.Epoch))
                {
                    Forget(next.Request.Key, next.Stamp);
                }
            }
        }
        finally
        {
            Leave();
        }
    }

    /// <summary>
    /// Lets go of what the render threads share, for a thread that stops or for the dispose. Another thread may still wait on the
    /// semaphore or finish a tile, so only the last of them releases it.
    /// </summary>
    private void Leave()
    {
        if (Interlocked.Decrement(ref _liveWorkers) == 0)
        {
            ReleaseSharedResources();
        }
    }

    /// <summary>Disposes the tiles nobody took, completes the signals and releases the semaphore and shutdown source the render threads share.</summary>
    private void ReleaseSharedResources()
    {
        while (_finished.TryDequeue(out var finished))
        {
            finished.Tile.Surface.Dispose();
        }

        _completed.OnCompleted();
        _completed.Dispose();
        _visibleRequested.OnCompleted();
        _visibleRequested.Dispose();
        _signal.Dispose();
        _shutdown.Dispose();
    }

    /// <summary>Checks whether an earlier request was invalidated, with the queue gate held.</summary>
    /// <param name="key">The tile key.</param>
    /// <param name="epoch">The request's epoch.</param>
    /// <returns>Whether the document changed during the request.</returns>
    private bool IsInvalidated(in TileKey key, long epoch) =>
        _invalidated.TryGetValue(key.SourceId, out var changed) && epoch < changed;

    /// <summary>Prepares the request's page without occupying the render thread when the page has to wait for external resources.</summary>
    /// <param name="next">The request taken from the queue.</param>
    /// <param name="shutdown">Ends the wait when the scheduler stops.</param>
    /// <returns>
    /// <see langword="true"/> when the page was ready as the subscription was made and the tile can be drawn now; otherwise the
    /// request is requeued once the page is ready, or dropped when it fails, is cancelled or ends without being ready.
    /// </returns>
    private bool PreparedAtOnce(in Dequeued next, CancellationToken shutdown)
    {
        // A request cannot be captured by reference, so what the wait needs is taken from it here.
        var key = next.Request.Key;
        var document = next.Request.Source;
        var sheet = next.Request.Render.Sheet;
        var epoch = next.Epoch;
        var stamp = next.Stamp;
        var wait = new PreparationWait();
        var arrived = false;

        // The wait ends by itself, when its work is cancelled, or when the scheduler stops, so nothing needs to hold the subscription.
        // The wait object and the pipeline are allocated per tile that is prepared; this runs on the render thread, not the frame path.
        _ = Signal.Defer(() => document.Prepare(sheet))
            .ThrowWhenCancelled(WorkToken(next.Request))
            .Catch<RxVoid, Exception>(exception => PreparationFailed(exception, key, stamp))
            .TakeUntil(shutdown)
            .SubscribeSafe(
                _ =>
                {
                    arrived = true;
                    if (wait.ArrivedAfterReturn())
                    {
                        PreparedLater(key, document, epoch, stamp);
                    }
                },
                error =>
                {
                    Forget(key, stamp);
                    LogMessages.Failed(Logger, error, "Page preparation");
                },
                () =>
                {
                    // A page that never says it is ready would leave its tile pending for good.
                    if (!arrived)
                    {
                        Forget(key, stamp);
                    }
                });
        return wait.ReadyBeforeReturn();
    }

    /// <summary>
    /// Records that a page is now prepared, so its tile is drawn without being prepared again, and puts the request that waited back
    /// in the queue. A page that is asked to be prepared again each time it is dequeued would otherwise never be drawn when it is
    /// never ready at once.
    /// </summary>
    /// <param name="key">The tile of the request that waited.</param>
    /// <param name="source">The document that prepared the page.</param>
    /// <param name="epoch">The invalidation epoch the preparation started under.</param>
    /// <param name="stamp">The queue stamp of the entry that waited.</param>
    private void PreparedLater(TileKey key, ISheetSource source, long epoch, long stamp)
    {
        lock (_gate)
        {
            ref var pending = ref CollectionsMarshal.GetValueRefOrNullRef(_pending, key);
            if (Volatile.Read(ref _disposed) != 0 || Unsafe.IsNullRef(ref pending) || IsInvalidated(key, epoch))
            {
                return;
            }

            // Whatever asks for the tile now has its page ready, even when the entry that waited was replaced meanwhile.
            pending = pending with { PreparedBy = source };
            if (!pending.Started || pending.Stamp != stamp)
            {
                return;
            }

            // Whether the latest request is still wanted is judged as it is dequeued.
            var again = NextStamp(pending.Latest.Priority);
            pending = pending with { Started = false, Stamp = again };
            _queue.Enqueue(new(key, again));
        }

        _ = WakeRenderThread(1);
    }

    /// <summary>Drops a request whose page could not be prepared, unless the failure means the process is failing.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="key">The tile of the request that waited.</param>
    /// <param name="stamp">The queue stamp of the entry that waited.</param>
    /// <returns>A signal that ends, or fails with the same error when it must not be hidden.</returns>
    private IObservable<RxVoid> PreparationFailed(Exception exception, TileKey key, long stamp)
    {
        if (!IsRecoverable(exception))
        {
            return Signal.Throw<RxVoid>(exception);
        }

        LogMessages.CarriedOn(Logger, exception, $"Page preparation failed for {key}.");
        Forget(key, stamp);
        return Signal.Empty<RxVoid>();
    }

    /// <summary>Dequeues the latest request for the next live key, discarding stale and superseded entries.</summary>
    /// <param name="next">The request to render.</param>
    /// <returns><see langword="true"/> when a request should be rendered.</returns>
    private bool TryDequeue(out Dequeued next)
    {
        lock (_gate)
        {
            while (_queue.TryDequeue(out var entry))
            {
                ref var pending = ref CollectionsMarshal.GetValueRefOrNullRef(_pending, entry.Key);

                // A key queued again at another priority leaves its earlier entry behind; only the entry holding the
                // pending tile's current stamp is live.
                if (Unsafe.IsNullRef(ref pending) || pending.Started || pending.Stamp != entry.Stamp)
                {
                    continue;
                }

                var request = pending.Latest;
                if (request.Generation != request.Client.Generation || request.Source.IsDisposed || request.CancellationToken.IsCancellationRequested)
                {
                    RemovePending(entry.Key);
                    continue;
                }

                next = new(request, _epoch, entry.Stamp, ReferenceEquals(pending.PreparedBy, request.Source));
                pending = pending with { Started = true, Epoch = _epoch };
                return true;
            }

            next = default;
            return false;
        }
    }

    /// <summary>Clears a taken tile's pending entry, unless its document changed after the render started.</summary>
    /// <param name="finished">The finished render.</param>
    /// <returns><see langword="true"/> when the tile shows current content.</returns>
    private bool TryRelease(in FinishedTile finished)
    {
        var key = finished.Tile.Key;
        lock (_gate)
        {
            if (!_pending.TryGetValue(key, out var pending))
            {
                return false;
            }

            // Generations may differ: a client that asked for the tile again while it rendered still wants it.
            var sameRender = pending.Started
                && pending.Epoch == finished.Epoch
                && ReferenceEquals(pending.Latest.Client, finished.Request.Client)
                && ReferenceEquals(pending.Latest.Source, finished.Request.Source);
            if (!sameRender)
            {
                return false;
            }

            RemovePending(key);
            return !IsFinishedStale(pending.Latest, key, finished.Epoch);
        }
    }

    /// <summary>Renders one request and publishes the result.</summary>
    /// <param name="request">The request.</param>
    /// <param name="epoch">The invalidation epoch the render started under.</param>
    /// <returns><see langword="true"/> when a tile was published.</returns>
    private bool Execute(in RenderRequest request, long epoch)
    {
        IRenderSurface? surface = null;
        try
        {
            request.CancellationToken.ThrowIfCancellationRequested();
            surface = _surfaceFactory.Create(request.Width, request.Height);
            var completed = surface is IRenderPreparationSurface preparation
                ? preparation.Prepare(request, WorkToken(request))
                : surface.Write(new RenderJob(request, this), RenderInto);
            if (!completed)
            {
                surface.Dispose();
                return false;
            }
        }
        catch (ObjectDisposedException)
        {
            // A source already disposed was dropped from the queue; this is one disposed by another thread in the middle of the render.
            surface?.Dispose();
            return false;
        }
        catch (OperationCanceledException) when (IsWorkCancelled(request))
        {
            surface?.Dispose();
            return false;
        }
        catch (Exception ex) when (IsRecoverable(ex))
        {
            // A damaged file or a failed read must lose its tile, not the render thread and the process.
            LogMessages.CarriedOn(Logger, ex, $"Render failed for {request.Key}.");
            surface?.Dispose();
            return false;
        }

        if (IsWorkCancelled(request))
        {
            surface.Dispose();
            return false;
        }

        _finished.Enqueue(new(new(request.Key, surface), epoch, request));
        if (Interlocked.Exchange(ref _notificationPending, 1) == 0)
        {
            // The UI may clear the flag while this notification is still being sent, which lets a second render thread in.
            lock (_notifyGate)
            {
                _completed.OnNext(RxVoid.Default);
            }
        }

        return true;
    }

    /// <summary>Removes a key from the pending map after a failed or skipped render.</summary>
    /// <param name="key">The key.</param>
    /// <param name="stamp">The queue stamp of the entry that was taken.</param>
    private void Forget(in TileKey key, long stamp)
    {
        lock (_gate)
        {
            // Only the entry this work started is removed. A newer request for the tile, queued after an invalidation or by another
            // client, has a stamp of its own and stays, whether or not a render thread has taken it since.
            if (_pending.TryGetValue(key, out var pending) && pending.Started && pending.Stamp == stamp)
            {
                RemovePending(key);
            }
        }
    }

    /// <summary>The latest request for a pending tile.</summary>
    /// <param name="Latest">The most recent request.</param>
    /// <param name="Started">Whether the render thread has taken it.</param>
    /// <param name="Epoch">The invalidation epoch when the render started.</param>
    /// <param name="Stamp">The queue stamp of the live entry for this tile; entries with another stamp are stale.</param>
    private readonly record struct PendingTile(RenderRequest Latest, bool Started, long Epoch, long Stamp)
    {
        /// <summary>Gets the document that said this tile's page is ready after making it wait, or <see langword="null"/>.</summary>
        public ISheetSource? PreparedBy { get; init; }
    }

    /// <summary>A request taken from the queue to be drawn.</summary>
    /// <param name="Request">The request.</param>
    /// <param name="Epoch">The invalidation epoch the render starts under.</param>
    /// <param name="Stamp">The queue stamp of the entry taken.</param>
    /// <param name="Prepared">Whether the page is already known to be ready.</param>
    private readonly record struct Dequeued(RenderRequest Request, long Epoch, long Stamp, bool Prepared);

    /// <summary>A request and the scheduler that judges whether its result is still wanted, passed to the surface writer.</summary>
    /// <param name="Request">The request.</param>
    /// <param name="Scheduler">The scheduler.</param>
    private readonly record struct RenderJob(RenderRequest Request, RenderScheduler Scheduler);

    /// <summary>A finished render with the invalidation epoch it started under.</summary>
    /// <param name="Tile">The tile.</param>
    /// <param name="Epoch">The epoch.</param>
    /// <param name="Request">The request that produced the surface.</param>
    private readonly record struct FinishedTile(RenderedTile Tile, long Epoch, RenderRequest Request);
}
