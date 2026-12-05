// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Core.Rendering;

namespace HyperUI.Controls.Sheets;

/// <summary>
/// The tiles every sheet view of an app shares: the render threads that make them and the cache that keeps them within a memory
/// budget. The app makes one from its window's surfaces, hands it to each sheet view, and disposes it after them.
/// </summary>
[DebuggerDisplay("SheetRenderer: {Cache.Count} tiles")]
public sealed class SheetRenderer : IDisposable
{
    /// <summary>The memory the cache keeps by default: 384 MiB.</summary>
    private const long DefaultBudget = 384L << 20;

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
    public SheetRenderer(IRenderSurfaceFactory surfaces, long budgetBytes, int workers)
    {
        Cache = new(budgetBytes);
        Scheduler = new(surfaces, workers);
    }

    /// <summary>Gets the cached tiles and previews.</summary>
    public TileCache Cache { get; }

    /// <summary>Gets the render threads.</summary>
    public RenderScheduler Scheduler { get; }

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

    /// <summary>Forgets everything rendered for a source, as when its sheets change.</summary>
    /// <param name="sourceId">The source.</param>
    public void Forget(int sourceId)
    {
        Scheduler.Invalidate(sourceId);
        Cache.RemoveDocument(sourceId);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Scheduler.Dispose();
        Cache.Dispose();
    }
}
