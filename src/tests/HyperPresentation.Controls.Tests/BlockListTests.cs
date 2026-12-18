// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using HyperPresentation.Text;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list shows its blocks on paper, loads only the groups near the screen, scrolls and sets its text from its typography.</summary>
public sealed class BlockListTests
{
    /// <summary>The blocks of a long list.</summary>
    private const int Long = 200;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>A block a long way down.</summary>
    private const int Down = 120;

    /// <summary>A text size the typography asks for.</summary>
    private const double Large = 30;

    /// <summary>The most characters a line holds in the narrow typography.</summary>
    private const int Few = 12;

    /// <summary>A background colour the typography asks for.</summary>
    private const uint Cream = 0xFFF5EDDC;

    /// <summary>A text colour the typography asks for.</summary>
    private const uint Brown = 0xFF3B2A1A;

    /// <summary>The notches the wheel is turned.</summary>
    private const int Notches = 5;

    /// <summary>Checks the blocks are drawn on the window's content colours, with a scroll extent for all of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_ShowsBlocksOnPaper()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var palette = fixture.Driver.Host.Look.Palette;
        var view = fixture.View;

        await Assert.That(fixture.List.Count).IsEqualTo(Long);
        await Assert.That(fixture.Driver.Frame.Pixel((int)view.X + 1, (int)view.Y + 1)).IsEqualTo(palette.View.Background);
        await Assert.That(fixture.Has(fixture.BoxOf(0), palette.View.Foreground)).IsTrue();
        await Assert.That(fixture.Pane.HasScrollExtent).IsTrue();
        await Assert.That(fixture.Pane.Scroll.Extent.Height).IsGreaterThan(view.Height);
        await Assert.That(fixture.Content.FirstShown).IsEqualTo(0);
        await Assert.That(fixture.Content.LastShown).IsGreaterThan(0);
    }

    /// <summary>Checks the typography's paper and ink replace the window's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paper_AndInk_ReplaceTheWindowsColours()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var view = fixture.View;

        fixture.List.Paper = Cream;
        fixture.List.Ink = Brown;
        fixture.Settle();

        await Assert.That(fixture.Driver.Frame.Pixel((int)view.X + 1, (int)view.Y + 1)).IsEqualTo(Cream);
        await Assert.That(fixture.Has(fixture.BoxOf(0), Brown)).IsTrue();
        await Assert.That(fixture.List.Paper).IsEqualTo(Cream);
        await Assert.That(fixture.List.Ink).IsEqualTo(Brown);
    }

    /// <summary>Checks only the groups near the screen are asked for, and that blocks show once their group arrives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_AsksOnlyForTheGroupsNearTheScreen()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Long), Group);
        using var fixture = new BlockListFixture(new BlockList { Source = source });
        var palette = fixture.Driver.Host.Look.Palette;
        var asked = source.Requested;
        var before = fixture.Has(fixture.BoxOf(0), palette.View.Foreground);

        _ = source.Open(0);
        var shown = await Condition.MetAsync(() =>
        {
            fixture.Driver.Paint();
            return fixture.Content.Store.Get(0) is not null;
        });
        fixture.Settle();

        await Assert.That(asked).Contains(0);
        await Assert.That(asked.Max()).IsLessThan(Long / Group / (1 + 1));
        await Assert.That(before).IsFalse();
        await Assert.That(shown).IsTrue();
        await Assert.That(fixture.Has(fixture.BoxOf(0), palette.View.Foreground)).IsTrue();
    }

    /// <summary>Checks the list keeps the name it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Name_IsKept()
    {
        using var list = new BlockList { Name = "chapter" };

        await Assert.That(list.Name).IsEqualTo("chapter");
    }

    /// <summary>Checks scrolling a long way lets go of the groups left behind, keeping their heights so the scroll bar stays true.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_LetsGoOfGroupsLeftBehind()
    {
        using var fixture = new BlockListFixture(Long, 1 + 1 + 1);
        var first = fixture.Content.Flow.HeightOf(0);

        for (var block = 0; block < Long; block += Group)
        {
            fixture.List.FirstVisible = block;
            fixture.Settle();
        }

        await Assert.That(fixture.Content.Flow.LinesOf(0)).IsNull();
        await Assert.That(fixture.Content.Store.Loaded.Count).IsLessThanOrEqualTo(Group);
        await Assert.That(fixture.Content.Flow.HeightOf(0)).IsEqualTo(first);
    }

    /// <summary>Checks a group that fails is logged on the window's logger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_LogsAGroupThatFails()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Long), Group);
        var logger = new RecordingLogger();
        using var fixture = new BlockListFixture(new BlockList { Source = source });
        fixture.Driver.Host.Logger = logger;

        _ = source.Fail(0);
        var logged = await Condition.MetAsync(() =>
        {
            fixture.Driver.Paint();
            return logger.Entries.Length > 0;
        });

        await Assert.That(logged).IsTrue();
        await Assert.That(logger.Entries[0].Exception).IsNotNull();
    }

    /// <summary>Checks setting the first visible block scrolls to it without a signal, and a scroll by the wheel is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstVisible_ScrollsAndReportsOnlyTheUsersScrolls()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var moves = new List<int>();
        using var watch = fixture.List.FirstVisibleChanged.SubscribeSafe(moves.Add);

        fixture.List.FirstVisible = Down;
        fixture.Settle();
        var arrived = fixture.List.FirstVisible;
        var silent = moves.Count;
        _ = fixture.Driver.Move(fixture.View.X + 1, fixture.View.Y + 1);
        var wheeled = fixture.Driver.Wheel(-Notches);
        fixture.Settle();
        fixture.List.ScrollToItem(0);
        fixture.Settle();

        await Assert.That(arrived).IsEqualTo(Down);
        await Assert.That(silent).IsEqualTo(0);
        await Assert.That(wheeled).IsTrue();
        await Assert.That(moves).IsNotEmpty();
        await Assert.That(moves[0]).IsGreaterThan(Down);
        await Assert.That(fixture.List.FirstVisible).IsEqualTo(0);
    }

    /// <summary>Checks the scroll bar moves the first visible block and signals it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstVisible_FollowsTheScrollBar()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var moves = new List<int>();
        using var watch = fixture.List.FirstVisibleChanged.SubscribeSafe(moves.Add);

        fixture.Pane.ScrollTo(0, fixture.Pane.Scroll.Extent.Height / (1 + 1));
        fixture.Settle();

        await Assert.That(moves).IsNotEmpty();
        await Assert.That(fixture.List.FirstVisible).IsGreaterThan(Long / Group);
    }

    /// <summary>Checks the typography members change how the blocks are set, and values that make no sense are put right.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typography_ChangesTheHeightsAndPutsRightOddValues()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var plain = fixture.Pane.Scroll.Extent.Height;

        fixture.List.FontSize = Large;
        fixture.Settle();
        var larger = fixture.Pane.Scroll.Extent.Height;
        fixture.List.FontSize = double.NaN;
        var size = fixture.List.FontSize;
        fixture.List.FontSize = 0;
        fixture.List.LineSpacing = double.NaN;
        var lines = fixture.List.LineSpacing;
        fixture.List.ParagraphSpacing = double.NaN;
        var paragraphs = fixture.List.ParagraphSpacing;
        fixture.List.MaxLineChars = AtRunTime.Value(-1);
        var chars = fixture.List.MaxLineChars;
        fixture.List.FontFamily = TextFamily.Mono;
        fixture.List.MaxLineChars = Few;
        fixture.Settle();
        var narrow = fixture.Pane.Scroll.Extent.Height;
        var column = fixture.Content.ColumnWidth;
        fixture.List.FontFamily = TextFamily.Mono;

        await Assert.That(larger).IsGreaterThan(plain);
        await Assert.That(size).IsEqualTo(0);
        await Assert.That(lines).IsEqualTo(TextTypography.DefaultLineSpacing);
        await Assert.That(paragraphs).IsEqualTo(TextTypography.DefaultParagraphSpacing);
        await Assert.That(chars).IsEqualTo(0);
        await Assert.That(fixture.List.FontFamily).IsEqualTo(TextFamily.Mono);
        await Assert.That(fixture.List.MaxLineChars).IsEqualTo(Few);
        await Assert.That(column).IsLessThan(fixture.View.Width);
        await Assert.That(narrow).IsGreaterThan(plain);
    }

    /// <summary>Checks line and paragraph spacing make the blocks taller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spacing_MakesTheBlocksTaller()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var plain = fixture.Pane.Scroll.Extent.Height;

        fixture.List.LineSpacing = (1 + 1) * 1.0;
        fixture.Settle();
        var lines = fixture.Pane.Scroll.Extent.Height;
        fixture.List.ParagraphSpacing = (1 + 1) * 1.0;
        fixture.Settle();

        await Assert.That(lines).IsGreaterThan(plain);
        await Assert.That(fixture.Pane.Scroll.Extent.Height).IsGreaterThan(lines);
        await Assert.That(fixture.List.LineSpacing).IsEqualTo(1 + 1);
        await Assert.That(fixture.List.ParagraphSpacing).IsEqualTo(1 + 1);
    }

    /// <summary>Checks a narrower window sets the blocks again over more lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_SetsTheBlocksAgain()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var wide = fixture.Pane.Scroll.Extent.Height;

        fixture.Driver.Resize(BlockListFixture.Width / (1 + 1), BlockListFixture.Height);
        fixture.Settle();

        await Assert.That(fixture.Pane.Scroll.Extent.Height).IsGreaterThan(wide);
    }

    /// <summary>Checks the current block fades the others, and the highlights draw behind the words they cover.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dimming_AndHighlights_ChangeWhatIsDrawn()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var look = fixture.Driver.Host.Look;
        var ink = look.Palette.View.Foreground;
        var paper = look.Palette.View.Background;
        var corner = fixture.BoxOf(0);

        fixture.List.Current = 1;
        fixture.List.Dimming = 1;
        fixture.Settle();
        var faded = fixture.Has(fixture.BoxOf(0), ink);
        var kept = fixture.Has(fixture.BoxOf(1), ink);
        fixture.List.Dimming = double.NaN;
        fixture.List.Current = -1;
        fixture.Settle();
        var unmarked = fixture.Driver.Frame.Pixel((int)corner.X + 1, (int)corner.Y + 1);
        fixture.List.Highlights = BlockSamples.Highlights();
        fixture.Settle();
        var marked = fixture.Driver.Frame.Pixel((int)corner.X + 1, (int)corner.Y + 1);
        fixture.List.Highlights = null!;

        await Assert.That(faded).IsFalse();
        await Assert.That(kept).IsTrue();
        await Assert.That(fixture.List.Dimming).IsEqualTo(0);
        await Assert.That(unmarked).IsEqualTo(paper);
        await Assert.That(marked).IsNotEqualTo(paper);
        await Assert.That(fixture.List.Highlights).IsEmpty();
    }

    /// <summary>Checks setting the current block from code scrolls it into view, clamps it, and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Current_ScrollsIntoViewWithoutASignal()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var signals = new List<int>();
        using var watch = fixture.List.CurrentChanged.SubscribeSafe(signals.Add);

        fixture.List.Current = Down;
        fixture.List.Current = Down;
        fixture.Settle();
        var shown = fixture.Content.FirstShown <= Down && Down <= fixture.Content.LastShown;
        fixture.List.Current = Long * (1 + 1);
        var clamped = fixture.List.Current;
        fixture.List.Current = AtRunTime.Value(-1 - 1);
        fixture.List.Current = 0;
        fixture.Settle();

        await Assert.That(shown).IsTrue();
        await Assert.That(clamped).IsEqualTo(Long - 1);
        await Assert.That(fixture.List.Current).IsEqualTo(0);
        await Assert.That(fixture.Content.FirstShown).IsEqualTo(0);
        await Assert.That(signals).IsEmpty();
    }

    /// <summary>Checks changing the source starts again from the top, and none shows no blocks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_StartsAgainWhenChanged()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var held = BlockSamples.Source(Long, Group);
        fixture.List.Source = held;
        fixture.List.FirstVisible = Down;
        fixture.List.Current = Down;
        fixture.Settle();

        fixture.List.Source = held;
        var same = fixture.List.FirstVisible;
        fixture.List.Source = BlockSamples.SmallSource();
        fixture.Settle();
        var small = fixture.List.Count;
        var current = fixture.List.Current;
        fixture.List.Source = null;
        fixture.Settle();

        await Assert.That(same).IsEqualTo(Down);
        await Assert.That(small).IsEqualTo(1 + 1 + 1);
        await Assert.That(current).IsEqualTo(-1);
        await Assert.That(fixture.List.Count).IsEqualTo(0);
        await Assert.That(fixture.List.Source).IsNull();
        await Assert.That(fixture.Pane.Scroll.Extent.Height).IsEqualTo(0);
    }

    /// <summary>Checks the label names the list for screen readers, and disposing the list stops its loads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_NamesTheListAndDisposeCancelsLoads()
    {
        var source = new GateBlockSource(BlockSamples.Blocks(Long), Group);
        var list = new BlockList { Source = source, Label = "Chapter one" };
        using var fixture = new BlockListFixture(list);
        var label = fixture.Pane.Label;
        list.Label = null!;
        var cleared = fixture.Pane.Label;

        list.Dispose();
        var cancelled = await Condition.MetAsync(() => source.Cancelled.Length > 0);

        await Assert.That(label).IsEqualTo("Chapter one");
        await Assert.That(cleared).IsEqualTo(string.Empty);
        await Assert.That(list.Label).IsEqualTo(string.Empty);
        await Assert.That(cancelled).IsTrue();
    }

    /// <summary>Checks a list in a row fills the row's height like a list does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_FillsItsPlaceInARow()
    {
        var list = new BlockList { Source = BlockSamples.Source(Group, Group) };
        using var row = new Row();
        row.Add(list);
        using var driver = new ElementDriver(row, BlockListFixture.Width, BlockListFixture.Height);

        await Assert.That(list.Bounds.Height).IsEqualTo(BlockListFixture.Height);
    }
}
