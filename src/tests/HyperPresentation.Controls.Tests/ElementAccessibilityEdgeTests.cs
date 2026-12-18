// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests the refusals and less travelled paths of what screen readers are told and may ask for.</summary>
public sealed class ElementAccessibilityEdgeTests
{
    /// <summary>The width and height of the test windows.</summary>
    private const int Side = 600;

    /// <summary>A number set on a value.</summary>
    private const double Level = 3;

    /// <summary>A number past the end of every range here.</summary>
    private const double Huge = 1000;

    /// <summary>A count of stars.</summary>
    private const int Stars = 5;

    /// <summary>A split position, in percent.</summary>
    private const double Divide = 40;

    /// <summary>A row text.</summary>
    private const string Alpha = "Alpha";

    /// <summary>A row text.</summary>
    private const string Beta = "Beta";

    /// <summary>Verifies that a value stamped as already told is not told again, and a new stamp is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Compare_TellsAStampedValueOnlyWhenItsStampMoves()
    {
        var slider = new Slider();
        using var driver = new ElementDriver(Stack(slider), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var bare = tree.Get(tree.IdOf(slider))! with { Value = null };
        var first = bare with { Value = new(string.Empty, 1, 0, Huge, 1) { Stamp = 1 } };
        var moved = first with { Value = first.Value! with { Current = Level } };
        var restamped = moved with { Value = moved.Value! with { Stamp = 1 + 1 } };
        var unstamped = first with { Value = first.Value! with { Stamp = 0 } };
        var told = new List<AccessibleChange>();
        using var heard = new Signal<AccessibleChange>();
        using var watch = heard.SubscribeSafe(told.Add);

        var same = AccessibleDifferences.Compare(first, moved, heard);
        var anew = AccessibleDifferences.Compare(moved, restamped, heard);
        var appeared = AccessibleDifferences.Compare(bare, first, heard);
        var plain = AccessibleDifferences.Compare(first, unstamped, heard);
        var gone = AccessibleDifferences.Compare(first, bare, heard);

        await Assert.That(same).IsFalse();
        await Assert.That(anew && appeared && plain && gone).IsTrue();
    }

    /// <summary>Verifies that a status bar's info bar is announced, and a hidden label's words are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StatusBar_AnnouncesItsInfoBarAndNotHiddenWords()
    {
        var label = new Label { Text = Alpha };
        var info = new InfoBar { Message = Alpha };
        var bar = new StatusBar();
        bar.Add(label);
        bar.Add(info);
        using var driver = new ElementDriver(Stack(bar), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        _ = tree.Get(tree.IdOf(label));
        _ = tree.Get(tree.IdOf(info));
        var told = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Announcement)
            {
                told.Add(change.Message!);
            }
        });

        info.Message = Beta;
        label.IsVisible = false;
        label.Text = Beta;
        driver.Paint();
        tree.Sync();

        await Assert.That(told).IsEquivalentTo([Beta]);
    }

    /// <summary>Verifies that each element with a range takes a number, and that others refuse one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Set_MovesEveryRangeAndRefusesTheRest()
    {
        var range = new RangeSlider { Maximum = Huge, Upper = Huge };
        var number = new NumberBox { Maximum = Huge };
        var scroll = new ScrollBar { Maximum = Huge };
        var rating = new Rating { Maximum = Stars };
        var split = new SplitView();
        var label = new Label();
        using var driver = new ElementDriver(Stack(range, number, scroll, rating, split, label), Side, Side);

        var taken = AccessibleValues.Set(range, Level)
            && AccessibleValues.Set(number, Level)
            && AccessibleValues.Set(scroll, Level)
            && AccessibleValues.Set(rating, Huge)
            && AccessibleValues.Set(split, Divide);
        var refused = AccessibleValues.Set(label, Level);
        number.IsEnabled = false;
        var disabled = AccessibleValues.Set(number, Level);
        var unchosen = AccessibleValues.Of(new SegmentedControl { Items = [Alpha], SelectedIndex = Stars })!;
        var past = AccessibleValues.Of(new SegmentedControl())!;

        await Assert.That(taken).IsTrue();
        await Assert.That(refused || disabled).IsFalse();
        await Assert.That(number.Value).IsEqualTo(Level);
        await Assert.That(scroll.Value).IsEqualTo(Level);
        await Assert.That(rating.Value).IsEqualTo(Stars);
        await Assert.That(unchosen.Text).IsEqualTo(string.Empty);
        await Assert.That(past.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a control whose chosen place is outside what it holds has no words for a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_GivesNoWordsForAPlaceThatIsNotThere()
    {
        var steps = new StepIndicator();
        var past = new StepIndicator { Steps = [Alpha], Current = Stars };
        var crumbs = new Breadcrumb { Items = [Alpha, Beta] };
        var focused = AccessibleValues.Of(crumbs);
        var emptied = AccessibleValues.Of(new Breadcrumb());
        var player = new MediaBar();
        var extra = new Canvas();
        player.Add(extra);

        await Assert.That(AccessibleValues.Of(steps)).IsNull();
        await Assert.That(AccessibleValues.Of(past)).IsNull();
        await Assert.That(focused!.Text).IsEqualTo(Alpha);
        await Assert.That(emptied).IsNull();
        await Assert.That(AccessibleValues.Of(extra)).IsNull();
    }

    /// <summary>Verifies that a number for a canvas's own element goes to its tree, unless the canvas is switched off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetValue_OfACanvasElementAsksItsTree()
    {
        var content = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = Side / (double)Stars, AccessibleContent = content };
        using var driver = new ElementDriver(Stack(canvas), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var inner = tree.HitTest((int)canvas.Bounds.X + 1, (int)canvas.Bounds.Y + 1);

        var usable = tree.SetValue(inner, Level);
        canvas.IsEnabled = false;
        var off = tree.SetValue(inner, Level);

        await Assert.That(usable || off).IsFalse();
    }

    /// <summary>Verifies that a text field's caret is placed where the window is on the screen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaretBounds_AreOnTheScreen()
    {
        var field = new TextField { Text = Alpha };
        using var window = new FakeWindow(Side, Side);
        using var driver = new ElementDriver(Stack(field), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var unplaced = tree.CaretBoundsOf(tree.IdOf(field))!.Value;
        window.ScreenOrigin = new(Stars, Stars);
        driver.Host.Platform = window;

        var placed = tree.CaretBoundsOf(tree.IdOf(field))!.Value;

        await Assert.That(placed.X).IsEqualTo(unplaced.X + Stars);
        await Assert.That(placed.Y).IsEqualTo(unplaced.Y + Stars);
    }

    /// <summary>Verifies that rows and tiles refuse the keyboard, a choice and expanding when asked past their ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parts_RefuseWhatIsNotThere()
    {
        var list = new ListView { Items = [Alpha], IsMultiSelect = true };
        var table = new Table { Columns = [Alpha], Rows = [[Beta]] };
        var tiles = new TileView { Tiles = [new(Alpha, null)] };
        var open = new TreeView { Roots = [new(Alpha, [new(Beta, [])]), new(Beta)] };
        using var driver = new ElementDriver(Stack(list, table, tiles, open), Side, Side);
        IAccessibleParts[] all = [list, table, tiles, open];

        var refused = Array.Exists(all, static parts => parts.FocusPart(-1) || parts.FocusPart(parts.PartCount));
        var flat = ((IAccessibleParts)list).ExpandPart(0, true);
        IAccessibleParts tree = open;
        var expanded = tree.ExpandPart(0, true);
        var bad = tree.ExpandPart(-1, true) || tree.ExpandPart(tree.PartCount, true) || tree.ExpandPart(tree.PartCount - 1, true);

        await Assert.That(refused || flat || bad).IsFalse();
        await Assert.That(expanded).IsTrue();
    }

    /// <summary>Verifies that a row or tile that exists is chosen, and one past either end is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_TakesOnlyARowThatExists()
    {
        var list = new ListView { Items = [Alpha], IsMultiSelect = true };
        var table = new Table { Columns = [Alpha], Rows = [[Beta]] };
        var tiles = new TileView { Tiles = [new(Alpha, null)] };
        using var driver = new ElementDriver(Stack(list, table, tiles), Side, Side);

        var chosen = ChooseEach(driver.Host, list, table, tiles, 0);
        var before = ChooseEach(driver.Host, list, table, tiles, -1);
        var after = ChooseEach(driver.Host, list, table, tiles, 1);

        await Assert.That(chosen).IsEqualTo(1 + 1 + 1);
        await Assert.That(before + after).IsEqualTo(0);
    }

    /// <summary>Verifies that nothing is chosen in a view that is switched off, and words with no heading stand alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_RefusesAViewThatIsSwitchedOff()
    {
        var list = new ListView { Items = [Alpha], IsEnabled = false };
        var table = new Table { Columns = [Alpha], Rows = [[Beta]], IsEnabled = false };
        var tiles = new TileView { Tiles = [new(Alpha, null)], IsEnabled = false };
        using var driver = new ElementDriver(Stack(list, table, tiles), Side, Side);

        var off = ChooseEach(driver.Host, list, table, tiles, 0);
        var cells = RowParts.WordsOf(new Table { Columns = [string.Empty] }, [Alpha, Beta]);

        await Assert.That(off).IsEqualTo(0);
        await Assert.That(cells).IsEqualTo("Alpha, Beta");
    }

    /// <summary>Verifies that words added to a status bar after the reader attached are announced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StatusBar_AnnouncesWordsAddedLater()
    {
        var bar = new StatusBar();
        using var driver = new ElementDriver(Stack(bar), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Announcement)
            {
                told.Add(change.Message!);
            }
        });
        var label = new Label();
        bar.Add(label);

        label.Text = Beta;
        driver.Paint();
        tree.Sync();

        await Assert.That(told).IsEquivalentTo([Beta]);
    }

    /// <summary>Verifies that words changed and changed back before the next frame are not announced again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StatusBar_DoesNotAnnounceWordsThatEndTheFrameAsTheyWere()
    {
        var bar = new StatusBar();
        using var driver = new ElementDriver(Stack(bar), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Announcement)
            {
                told.Add(change.Message!);
            }
        });
        var label = new Label();
        bar.Add(label);
        label.Text = Beta;
        driver.Paint();
        tree.Sync();

        label.Text = Alpha;
        label.Text = Beta;
        driver.Paint();
        tree.Sync();

        await Assert.That(told).IsEquivalentTo([Beta]);
    }

    /// <summary>Verifies that words of a touched element the regions never saw join are announced, and announced once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LiveRegions_AnnounceTheWordsOfAnElementTheyNeverSawJoin()
    {
        var bar = new StatusBar();
        var label = new Label { Text = Beta };
        bar.Add(label);
        using var driver = new ElementDriver(Stack(bar), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var regions = new AccessibleLiveRegions();
        var told = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Announcement)
            {
                told.Add(change.Message!);
            }
        });

        regions.Touch(label);
        regions.Announce(tree);
        regions.Touch(label);
        regions.Announce(tree);

        await Assert.That(told).IsEquivalentTo([Beta]);
    }

    /// <summary>Verifies that screen readers are told of the keyboard's place when a window's state changes, with no frame drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateChanged_TellsScreenReaders()
    {
        using var window = new FakeWindow(Side, Side);
        var button = new Button { Text = Alpha };
        using var ui = UiWindow.Attach(window, Stack(button), new(Beta, 0, 0));
        var told = new List<AccessibleChangeKind>();
        using var watch = window.Tree!.Changes.SubscribeSafe(change => told.Add(change.Kind));
        ui.Host.Focus(button);

        window.Raise(new(WindowEventKind.StateChanged, 0, 0, 0, 0));

        await Assert.That(told).Contains(AccessibleChangeKind.Focus);
    }

    /// <summary>Verifies that a window with no way to screen readers takes a change of state with nothing to tell.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateChanged_WithNoBridge_TellsNobody()
    {
        using var window = new FakeWindow(Side, Side) { HasBridge = false };
        using var ui = UiWindow.Attach(window, Stack(new Button()), new(Beta, 0, 0));

        window.Raise(new(WindowEventKind.StateChanged, 0, 0, 0, 0));

        await Assert.That(window.Tree).IsNull();
    }

    /// <summary>Asks each view to choose a row, and counts those that did.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="table">The table.</param>
    /// <param name="tiles">The tiles.</param>
    /// <param name="index">The row.</param>
    /// <returns>How many chose it.</returns>
    private static int ChooseEach(ElementHost host, ListView list, Table table, TileView tiles, int index) =>
        (RowParts.Choose(host, list, index) ? 1 : 0) + (RowParts.Choose(host, table, index) ? 1 : 0) + (RowParts.Choose(host, tiles, index) ? 1 : 0);

    /// <summary>Puts elements in a column.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The column.</returns>
    private static Column Stack(params IElement[] children)
    {
        var column = new Column();
        foreach (var child in children)
        {
            column.Add(child);
        }

        return column;
    }
}
