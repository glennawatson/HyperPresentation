// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Rendering.Cpu;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the sheet renderer that joins the tile cache, the scheduler and the neighbour preparer.</summary>
public sealed class SheetRendererTests
{
    /// <summary>The default cache budget in bytes.</summary>
    private const long DefaultBudget = 384L << 20;

    /// <summary>A small cache budget.</summary>
    private const long Budget = 1L << 20;

    /// <summary>The render threads of the test renderers.</summary>
    private const int Workers = 1;

    /// <summary>The side of a test tile in pixels.</summary>
    private const int TileSide = 4;

    /// <summary>The sheets of a test source.</summary>
    private const int Sheets = 10;

    /// <summary>The sheet visited.</summary>
    private const int Visited = 5;

    /// <summary>The scale visited at.</summary>
    private const float Scale = 1F;

    /// <summary>Verifies that the short constructor uses the default budget, and its parts are joined.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_UsesTheDefaultBudget()
    {
        using var renderer = new SheetRenderer(new CpuSurfaceFactory());

        await Assert.That(renderer.Cache.BudgetBytes).IsEqualTo(DefaultBudget);
        await Assert.That(renderer.Scheduler).IsNotNull();
        await Assert.That(renderer.Neighbours).IsNotNull();
    }

    /// <summary>Verifies that collecting moves finished tiles into the cache, and forgetting a document drops its tiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CollectAndForget_MoveTilesInAndOut()
    {
        using var source = new ScriptedSource(Sheets);
        using var renderer = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);
        var client = new RenderClient();
        var request = Ask(source, client);
        var emptyHandedBefore = renderer.Collect();

        _ = renderer.Scheduler.Request(request);
        var collected = await Condition.MetAsync(renderer.Collect);
        var held = renderer.Cache.Contains(request.Key);
        renderer.Forget(source.Id);

        await Assert.That(emptyHandedBefore).IsFalse();
        await Assert.That(collected).IsTrue();
        await Assert.That(held).IsTrue();
        await Assert.That(renderer.Cache.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that forgetting a source prepares the sheets beside the one read again, as their old preparation is stale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Forget_PreparesTheNeighboursAgain()
    {
        using var source = new ScriptedSource(Sheets);
        using var renderer = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);

        renderer.Neighbours.Visit(source, Visited, Scale);
        var prepared = await Condition.MetAsync(() => source.Prepares > 1);
        renderer.Forget(source.Id);
        var before = source.Prepares;
        renderer.Neighbours.Visit(source, Visited, Scale);
        var again = await Condition.MetAsync(() => source.Prepares > before);

        await Assert.That(prepared).IsTrue();
        await Assert.That(again).IsTrue();
    }

    /// <summary>Verifies that a closed renderer ends its signal, and a source closed after it changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_EndsTheSignalAndForgettingAfterItIsHarmless()
    {
        var ended = new List<string>();
        var renderer = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);
        using var watch = renderer.Forgotten.SubscribeSafe(_ => ended.Add("forgotten"), static _ => { }, () => ended.Add("completed"));

        renderer.Dispose();
        renderer.Forget(Visited);
        renderer.Forget(Visited, 0);

        await Assert.That(ended).IsEquivalentTo(["completed"]);
    }

    /// <summary>Verifies that visible work cancels neighbour preparation, which resumes once nothing visible is left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VisibleWork_MakesNeighbourPreparationStandAside()
    {
        using var source = new ScriptedSource(Sheets);
        using var visible = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => source.Prepares == 1 ? gate : Signal.Return(RxVoid.Default);
        using var renderer = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);
        var client = new RenderClient();

        renderer.Neighbours.Visit(source, Visited, Scale);
        var preparing = await Condition.MetAsync(() => source.Prepares == 1);
        _ = renderer.Scheduler.Request(Ask(visible, client));
        var tiles = await Condition.MetAsync(renderer.Collect);
        var resumed = await Condition.MetAsync(() => source.Prepares > 1);

        await Assert.That(preparing).IsTrue();
        await Assert.That(tiles).IsTrue();
        await Assert.That(resumed).IsTrue();
    }

    /// <summary>Makes a visible request for a tile.</summary>
    /// <param name="source">The source.</param>
    /// <param name="client">The client.</param>
    /// <returns>The request.</returns>
    private static RenderRequest Ask(ScriptedSource source, RenderClient client) =>
        new(
            new TileKey(source.Id, 0, 1, 0, 0, 0),
            source,
            new SheetRender(0, 1, 0, 0),
            TileSide,
            TileSide,
            RenderPriority.Visible,
            client,
            client.Generation,
            SheetTone.None);
}
