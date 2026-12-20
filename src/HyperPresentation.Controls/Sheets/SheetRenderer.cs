// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Shared;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// The tiles every sheet view of an app shares: the render threads that make them, the cache that keeps them within a memory
/// budget, and the preparation of the sheets either side of the one being read while the screen is served. The app makes one from
/// its window's surfaces, hands it to each sheet view, and disposes it after them.
/// </summary>
[DebuggerDisplay("SheetRenderer: {Cache.Count} tiles")]
public sealed class SheetRenderer : IDisposable
{
    /// <summary>The memory the cache keeps by default: 384 MiB.</summary>
    private const long DefaultBudget = 384L << 20;

    /// <summary>Tells the views what was forgotten.</summary>
    private readonly Signal<ForgottenSheets> _forgotten = new();

    /// <summary>Lets preparation stand aside while something on screen is drawn.</summary>
    private readonly IDisposable _preempt;

    /// <summary>Initializes a new instance of the <see cref="SheetRenderer"/> class with the default budget and render threads.</summary>
    /// <param name="surfaces">Makes the surfaces tiles are rendered into, as the window's render backend gives them.</param>
    public SheetRenderer(IRenderSurfaceFactory surfaces)
        : this(surfaces, DefaultBudget, RenderScheduler.DefaultWorkers)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SheetRenderer"/> class.</summary>
    /// <param name="surfaces">Makes the surfaces tiles are rendered into.</param>
    /// <param name="budgetBytes">The most memory the cached tiles take.</param>
    /// <param name="workers">The render threads.</param>
    public SheetRenderer(IRenderSurfaceFactory surfaces, [Range(1.0, double.PositiveInfinity)] long budgetBytes, [Range(1, int.MaxValue)] int workers)
        : this(surfaces, budgetBytes, workers, NullLogger.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SheetRenderer"/> class that reports failures to a logger.</summary>
    /// <param name="surfaces">Makes the surfaces tiles are rendered into.</param>
    /// <param name="budgetBytes">The most memory the cached tiles take.</param>
    /// <param name="workers">The render threads.</param>
    /// <param name="logger">The logger failures are reported to.</param>
    public SheetRenderer(IRenderSurfaceFactory surfaces, [Range(1.0, double.PositiveInfinity)] long budgetBytes, [Range(1, int.MaxValue)] int workers, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        Logger = logger;
        Cache = new(budgetBytes);
        Scheduler = new(surfaces, workers) { Logger = logger };
        Neighbours = new(HasVisibleWork, UnderPressure, NeighbourPagePreparer.DefaultDebounce, TaskPoolSequencer.Default) { Logger = logger };

        // Something on screen needs drawing, so preparing the neighbouring sheets stands aside.
        _preempt = Scheduler.VisibleWorkRequested.SubscribeSafe(_ => Neighbours.Preempt(), LogMessages.SignalFailures(logger));
    }

    /// <summary>Gets the logger failures are reported to, which the render threads and the neighbour preparation share.</summary>
    public ILogger Logger { get; }

    /// <summary>Gets the cached tiles and previews.</summary>
    public TileCache Cache { get; }

    /// <summary>Gets the render threads.</summary>
    public RenderScheduler Scheduler { get; }

    /// <summary>Gets the preparation of the sheets either side of the one being read, which sources that prepare ahead use.</summary>
    public NeighbourPagePreparer Neighbours { get; }

    /// <summary>Gets what was forgotten, each time something is, on the thread that asked. Sheet views follow it, so they draw a changed sheet again.</summary>
    public IObservable<ForgottenSheets> Forgotten => _forgotten;

    /// <summary>Moves the tiles the render threads have finished into the cache. Runs on the UI thread at the start of a frame.</summary>
    /// <returns><see langword="true"/> when any arrived.</returns>
    public bool Collect()
    {
        var any = false;
        while (Scheduler.TryTakeCompleted(out var tile))
        {
            Cache.Add(tile.Key, tile.Surface);
            any = true;
        }

        return any;
    }

    /// <summary>
    /// Forgets everything rendered for a source, as when its sheets are added, removed or resized, or it closes. Every view showing
    /// the source lays it out and draws it again. Runs on the UI thread.
    /// </summary>
    /// <param name="sourceId">The source.</param>
    public void Forget(int sourceId)
    {
        Neighbours.Reset();
        Scheduler.Invalidate(sourceId);
        Cache.RemoveDocument(sourceId);
        Tell(new(sourceId, ForgottenSheets.AllSheets));
    }

    /// <summary>
    /// Forgets what was rendered of one sheet, as when what is on it changes but not its size. Every view showing the source draws
    /// the sheet again and keeps the others. Runs on the UI thread.
    /// </summary>
    /// <param name="sourceId">The source.</param>
    /// <param name="sheet">The sheet.</param>
    public void Forget(int sourceId, int sheet)
    {
        // A tile rendered before the change may still be on its way; dropping the requests keeps it out of the cache.
        Scheduler.Invalidate(sourceId);
        Cache.RemovePage(sourceId, sheet);
        Tell(new(sourceId, sheet));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _forgotten.CompleteAndDispose();
        _preempt.Dispose();
        Neighbours.Dispose();
        Scheduler.Dispose();
        Cache.Dispose();
    }

    /// <summary>Tells the views what was forgotten. An app may close its documents after the renderer, when no view is left to tell.</summary>
    /// <param name="forgotten">What was forgotten.</param>
    private void Tell(ForgottenSheets forgotten)
    {
        if (_forgotten.IsDisposed)
        {
            return;
        }

        _forgotten.OnNext(forgotten);
    }

    /// <summary>Gets whether something on screen is queued or rendering.</summary>
    /// <returns><see langword="true"/> when it is.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool HasVisibleWork() => Scheduler.HasVisibleWork;

    /// <summary>Gets whether memory is short, so nothing is prepared ahead.</summary>
    /// <returns><see langword="true"/> when it is.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool UnderPressure() => MemoryPressure.IsShort(Cache, MemoryPressure.IsSystemHigh);
}
