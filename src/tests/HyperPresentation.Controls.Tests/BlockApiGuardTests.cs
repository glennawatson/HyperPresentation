// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the block list's public parts refuse missing objects and numbers that are not blocks, each with the right exception.</summary>
public sealed class BlockApiGuardTests
{
    /// <summary>A block number past the end of a flow of three blocks.</summary>
    private const int PastTheEnd = 3;

    /// <summary>Checks the objects a list is made of refuse nothing where they need something.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Construction_RefusesMissingObjects()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);

        await Assert.That(static () => new BlockListContent(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new BlockStore(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new BlockListTree(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new WrapRun(null!, "text", default, 1, 1)).Throws<ArgumentNullException>();
        await Assert.That(() => new WrapRun(look, null!, default, 1, 1)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks a wrapped line must lie inside the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Emit_RefusesLinesOutsideTheText()
    {
        using var frame = new CpuFrame(1, 1);
        var run = new WrapRun(TestLook.For(frame.Shapes), "abc", default, 1, 1);

        run.Emit(0, PastTheEnd);

        await Assert.That(run.Lines).Contains("abc");
        await Assert.That(() => run.Emit(AtRunTime.Value(-1), 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => run.Emit(1, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => run.Emit(0, PastTheEnd + 1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks the flow refuses a negative count, missing objects and numbers that are not blocks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Flow_RefusesBadArguments()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var flow = new BlockFlow();
        flow.Reset(PastTheEnd);
        var typography = TextTypography.Default;

        await Assert.That(() => flow.Reset(AtRunTime.Value(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => flow.Reset(int.MaxValue)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => flow.Measure(null!, typography, 1, 0, new("a"))).Throws<ArgumentNullException>();
        await Assert.That(() => flow.Measure(look, typography, 1, 0, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => flow.Measure(look, typography, 1, PastTheEnd, new("a"))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => flow.Rebuild(null!, typography)).Throws<ArgumentNullException>();
        await Assert.That(() => flow.Drop(AtRunTime.Value(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => flow.LinesOf(PastTheEnd)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => flow.HeightOf(PastTheEnd)).Throws<ArgumentOutOfRangeException>();
        flow.Drop(0);
        await Assert.That(flow.LinesOf(0)).IsNull();
    }

    /// <summary>Checks the store and the highlights refuse missing objects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StoreAndHighlights_RefuseMissingObjects()
    {
        using var store = new BlockStore(static () => { });

        await Assert.That(() => store.Want(0, 1, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => store.Drain(null!, NullLogger.Instance)).Throws<ArgumentNullException>();
        await Assert.That(() => store.Drain([], null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockHighlights.FirstOf(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the snapshot, the scroll, the input and the painter helpers refuse a missing list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Helpers_RefuseMissingLists()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var view = new LayoutRect(0, 0, 1, 1);
        var key = default(BlockListKey);
        using var content = new BlockListContent(new Canvas());

        await Assert.That(() => BlockListSnapshot.Build(content, view, null!, key)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListScroll.Sync(content, null!, view)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListPainter.Paint(content, null!, default)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListSnapshot.Build(null!, view, string.Empty, key)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListScroll.Sync(null!, look, view)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.SetSource(null!, null)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.ScrollTo(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.Reveal(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListScroll.AnchorAt(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListInput.Handle(null!, default(WindowEvent), view)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListInput.Move(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListInput.SetCurrent(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListInput.Choose(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => BlockListInput.BlockAt(null!, view, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => BlockListPainter.Paint(null!, null!, default)).Throws<ArgumentNullException>();
    }
}
