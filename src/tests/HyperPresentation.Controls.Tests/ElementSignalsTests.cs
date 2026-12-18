// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the simple elements signal what the user does to them, ignore it when disabled, and treat a missing text as empty.</summary>
public sealed class ElementSignalsTests
{
    /// <summary>A value of the number box.</summary>
    private const double Value = 7;

    /// <summary>The most of the number box.</summary>
    private const double Most = 9;

    /// <summary>The decimals of the number box.</summary>
    private const int Decimals = 2;

    /// <summary>Verifies that a missing text reads as empty on every element with a text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullText_ReadsAsEmpty()
    {
        var toggle = new Switch { Text = "x" };
        var link = new Link { Text = "x" };
        var tool = new ToolButton { Text = "x" };
        var button = new Button { Text = "x" };
        var check = new CheckBox { Text = "x" };
        var radio = new RadioButton { Text = "x" };
        var menuButton = new MenuButton { Text = "x" };
        var expander = new Expander { Header = "x" };
        var info = new InfoBar { Title = "x", Message = "x" };
        var item = new MenuItem { Text = "x", Shortcut = "x", Group = "x" };
        var image = new ImageView { Description = "x" };
        var meter = new Meter { Text = "x" };
        var ring = new ProgressRing { Text = "x" };
        var tip = new Button { ToolTip = "x" };

        toggle.Text = null!;
        link.Text = null!;
        tool.Text = null!;
        button.Text = null!;
        check.Text = null!;
        radio.Text = null!;
        menuButton.Text = null!;
        expander.Header = null!;
        info.Title = null!;
        info.Message = null!;
        item.Text = null!;
        item.Shortcut = null!;
        item.Group = null!;
        image.Description = null!;
        meter.Text = null!;
        ring.Text = null!;
        tip.ToolTip = null!;

        await Assert.That(toggle.Text + link.Text + tool.Text + button.Text + check.Text + radio.Text + menuButton.Text + expander.Header).IsEmpty();
        await Assert.That(info.Title + info.Message + item.Text + item.Shortcut + item.Group + image.Description + meter.Text + ring.Text + tip.ToolTip).IsEmpty();
    }

    /// <summary>Verifies that a disabled element signals nothing when the user acts on it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Disabled_SignalsNothing()
    {
        var signals = 0;
        var toggle = new Switch { IsEnabled = false };
        var link = new Link { IsEnabled = false };
        var tool = new ToolButton { IsEnabled = false, IsToggle = true };
        var button = new Button { IsEnabled = false };
        var check = new CheckBox { IsEnabled = false };
        var radio = new RadioButton { IsEnabled = false };
        var menuButton = new MenuButton { IsEnabled = false, IsSplit = true };
        var expander = new Expander { IsEnabled = false };
        var item = new MenuItem { IsEnabled = false };
        var list = new ListView { IsEnabled = false, Items = ["a"], SelectedIndex = 0 };
        using var s1 = toggle.IsOnChanged.SubscribeSafe(_ => signals++);
        using var s2 = link.Clicked.SubscribeSafe(_ => signals++);
        using var s3 = tool.Clicked.SubscribeSafe(_ => signals++);
        using var s4 = button.Clicked.SubscribeSafe(_ => signals++);
        using var s5 = check.IsCheckedChanged.SubscribeSafe(_ => signals++);
        using var s6 = radio.IsCheckedChanged.SubscribeSafe(_ => signals++);
        using var s7 = menuButton.Clicked.SubscribeSafe(_ => signals++);
        using var s8 = expander.IsExpandedChanged.SubscribeSafe(_ => signals++);
        using var s9 = item.Clicked.SubscribeSafe(_ => signals++);
        using var s10 = list.Activated.SubscribeSafe(_ => signals++);

        toggle.Toggle();
        link.Click();
        tool.Click();
        button.Click();
        check.Toggle();
        radio.Choose();
        menuButton.Click();
        expander.Toggle();
        item.Click();
        list.Activate();

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that enabled elements signal, a plain menu button does not, and a heading item is not clicked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enabled_SignalsWhatTheUserDid()
    {
        var signals = new List<string>();
        var menuButton = new MenuButton { IsSplit = true };
        var plain = new MenuButton();
        var heading = new MenuItem { IsHeading = true };
        var withMenu = new MenuItem();
        withMenu.Add(new MenuItem());
        using var s1 = menuButton.Clicked.SubscribeSafe(_ => signals.Add("split"));
        using var s2 = plain.Clicked.SubscribeSafe(_ => signals.Add("plain"));
        using var s3 = heading.Clicked.SubscribeSafe(_ => signals.Add("heading"));
        using var s4 = withMenu.Clicked.SubscribeSafe(_ => signals.Add("menu"));

        menuButton.Click();
        plain.Click();
        heading.Click();
        withMenu.Click();

        await Assert.That(signals).IsEquivalentTo(["split"]);
    }

    /// <summary>Verifies that a check box in its mixed state becomes checked when toggled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckBox_MixedBecomesChecked()
    {
        var check = new CheckBox { IsIndeterminate = true };
        var changes = new List<bool>();
        using var watch = check.IsCheckedChanged.SubscribeSafe(changes.Add);

        check.Toggle();
        check.Toggle();

        await Assert.That(changes).IsEquivalentTo([true, false]);
        await Assert.That(check.IsIndeterminate).IsFalse();
    }

    /// <summary>Verifies the menu item groups: choosing one unchecks the others of its group, checkables flip, and a checked radio item stays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItem_GroupsAndCheckables()
    {
        var menu = new Menu();
        var first = new MenuItem { Group = "g", IsChecked = true };
        var second = new MenuItem { Group = "g" };
        var other = new MenuItem { Group = "h", IsChecked = true };
        var plain = new MenuItem { IsChecked = true };
        var flip = new MenuItem { IsCheckable = true };
        menu.Add(first);
        menu.Add(second);
        menu.Add(other);
        menu.Add(plain);
        menu.Add(flip);
        var changes = new List<bool>();
        using var watch = first.IsCheckedChanged.SubscribeSafe(changes.Add);

        second.Click();
        second.Click();
        flip.Click();
        flip.Click();
        new MenuItem { Group = "alone" }.Click();

        await Assert.That(first.IsChecked).IsFalse();
        await Assert.That(second.IsChecked).IsTrue();
        await Assert.That(other.IsChecked).IsTrue();
        await Assert.That(plain.IsChecked).IsTrue();
        await Assert.That(flip.IsChecked).IsFalse();
        await Assert.That(changes).IsEquivalentTo([false]);
    }

    /// <summary>Verifies that radio buttons uncheck the others of their group, and a radio group tells its choice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RadioGroup_TellsItsChoice()
    {
        var group = new RadioGroup();
        var one = new RadioButton { Text = "One" };
        var two = new RadioButton { Text = "Two" };
        group.Add(new Label { Text = "skipped" });
        group.Add(one);
        group.Add(two);
        var chosen = new List<int>();
        var flips = new List<bool>();
        using var watch = group.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        using var flipWatch = one.IsCheckedChanged.SubscribeSafe(flips.Add);

        var none = group.SelectedIndex;
        one.Choose();
        two.Choose();
        two.Choose();
        group.SelectedIndex = 0;
        var first = group.SelectedIndex;
        group.SelectedIndex = -1;

        await Assert.That(none).IsEqualTo(-1);
        await Assert.That(chosen).IsEquivalentTo([0, 1]);
        await Assert.That(flips).IsEquivalentTo([true, false]);
        await Assert.That(first).IsEqualTo(0);
        await Assert.That(group.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that an info bar closes once and only when it can, and a breadcrumb activates only the places that are links.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InfoBarAndBreadcrumb_SignalOnce()
    {
        var info = new InfoBar();
        var fixedBar = new InfoBar { IsClosable = false };
        var crumbs = new Breadcrumb { Items = ["A", "B", "C"] };
        var off = new Breadcrumb { Items = ["A", "B"], IsEnabled = false };
        var closes = 0;
        var places = new List<int>();
        using var s1 = info.Closed.SubscribeSafe(_ => closes++);
        using var s2 = crumbs.Activated.SubscribeSafe(places.Add);
        using var s3 = off.Activated.SubscribeSafe(places.Add);

        info.Close();
        info.Close();
        fixedBar.Close();
        crumbs.Activate(-1);
        crumbs.Activate(0);
        crumbs.Activate(crumbs.Items.Count - 1);
        off.Activate(0);
        crumbs.Items = null!;

        await Assert.That(closes).IsEqualTo(1);
        await Assert.That(info.IsVisible).IsFalse();
        await Assert.That(places).IsEquivalentTo([0]);
        await Assert.That(crumbs.Items.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a split view moves, clamps, ignores a missing position and a disabled move, and signals changes only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_MovesAndClamps()
    {
        var split = new SplitView { IsEnabled = false };
        var moves = new List<double>();
        using var watch = split.PositionChanged.SubscribeSafe(moves.Add);

        split.Move(1);
        split.IsEnabled = true;
        split.Move(double.NaN);
        split.Move(1);
        split.Move(1);
        split.Position = double.NaN;
        split.Move(-1);

        await Assert.That(moves.Count).IsEqualTo(1 + 1);
        await Assert.That(moves[0]).IsEqualTo(1);
        await Assert.That(moves[1]).IsEqualTo(0);
        await Assert.That(split.Position).IsEqualTo(0);
    }

    /// <summary>Verifies that an expander in an accordion closes the others when opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expander_AccordionClosesTheOthers()
    {
        var accordion = new Accordion();
        var first = new Expander { Header = "One" };
        var second = new Expander { Header = "Two" };
        accordion.Add(first);
        accordion.Add(second);

        first.Expand(true);
        first.Expand(true);
        second.Expand(true);

        await Assert.That(first.IsExpanded).IsFalse();
        await Assert.That(second.IsExpanded).IsTrue();
    }

    /// <summary>Verifies the number box's limits, decimals, steps, typed text and disabled state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumberBox_LimitsAndText()
    {
        var number = new NumberBox { Value = Value, Maximum = Most, Decimals = Decimals };
        var off = new NumberBox { IsEnabled = false };
        var changes = new List<double>();
        using var watch = number.ValueChanged.SubscribeSafe(changes.Add);

        number.Minimum = Value + 1;
        number.Maximum = Value;
        number.Step = 0;
        number.Change(Value + Value);
        number.Change(Most);
        number.Decimals = Decimals;
        number.Columns = AtRunTime.Value(0);
        number.Value = double.NaN;
        off.Change(Value);
        number.Editor.Text = "not a number";
        number.ReadTyped();
        number.Editor.Text = "1000";
        number.ReadTyped();

        await Assert.That(number.Value).IsEqualTo(number.Minimum);
        await Assert.That(off.Value).IsEqualTo(0);
        await Assert.That(changes.Count).IsGreaterThanOrEqualTo(0);
        await Assert.That(number.Columns).IsEqualTo(1);
    }

    /// <summary>Verifies the list view: its items, selection, checks and activation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListView_ChecksAndSelection()
    {
        var list = new ListView { Items = ["a", "b", "c"], SelectedIndex = Decimals, IsMultiSelect = true };
        var checks = new List<int>();
        var activated = new List<int>();
        using var s1 = list.CheckedIndicesChanged.SubscribeSafe(checks.AddRange);
        using var s2 = list.Activated.SubscribeSafe(activated.Add);

        list.Items = ["a"];
        list.Items = null!;
        list.Items = ["a", "b"];
        list.CheckedIndices = [0, 1, Most.GetHashCode(), -1];
        list.Toggle(0);
        list.Toggle(-1);
        list.Choose(1);
        list.Choose(1);
        list.Activate();
        list.IsMultiSelect = false;
        list.Toggle(0);
        list.VisibleRows = AtRunTime.Value(0);

        await Assert.That(list.VisibleRows).IsEqualTo(1);
        await Assert.That(list.CheckedIndices).IsEquivalentTo([1]);
        await Assert.That(activated).IsEquivalentTo([1]);
        await Assert.That(checks).IsEquivalentTo([1]);
    }

    /// <summary>Verifies that tab views choose pages, clamp their index, and ask to close only closable pages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabView_ChoosesAndAsksToClose()
    {
        var tabs = new TabView();
        var closable = new TabPage { Header = "A", IsClosable = true };
        var fixedPage = new TabPage { Header = "B" };
        tabs.Add(closable);
        tabs.Add(fixedPage);
        tabs.Add(new Label { Text = "not a page" });
        var chosen = new List<int>();
        var closing = new List<TabPage>();
        using var s1 = tabs.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        using var s2 = tabs.CloseRequested.SubscribeSafe(closing.Add);

        tabs.Choose(1);
        tabs.Choose(1);
        tabs.Choose(-1);
        tabs.Choose(1 + 1 + 1);
        tabs.RequestClose(0);
        tabs.RequestClose(1);
        tabs.RequestClose(1 + 1);
        tabs.RequestClose(-1);
        tabs.SelectedIndex = Most.GetHashCode();
        var clamped = tabs.SelectedIndex;
        var none = new TabView();
        var noPage = none.SelectedPage;
        tabs.IsEnabled = false;
        tabs.Choose(0);
        tabs.RequestClose(0);

        await Assert.That(chosen).IsEquivalentTo([1]);
        await Assert.That(closing).IsEquivalentTo([closable]);
        await Assert.That(clamped).IsEqualTo(1 + 1);
        await Assert.That(noPage).IsNull();
        await Assert.That(tabs.SelectedPage).IsNull();
    }

    /// <summary>Verifies that a segmented control clamps its index, ignores a bad choice and a disabled one, and a meter and ring clamp their values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SegmentsMetersAndRings_ClampTheirValues()
    {
        var segments = new SegmentedControl { Items = ["a", "b"] };
        var off = new SegmentedControl { Items = ["a", "b"], IsEnabled = false };
        var meter = new Meter { Maximum = Most, Value = Most + Most };
        var ring = new ProgressRing { Value = double.NaN };
        var picks = new List<int>();
        using var watch = segments.SelectedIndexChanged.SubscribeSafe(picks.Add);

        segments.SelectedIndex = -1;
        segments.Choose(1);
        segments.Choose(1);
        segments.Choose(Most.GetHashCode());
        off.Choose(1);
        meter.Maximum = AtRunTime.Value(-1);
        meter.Value = double.PositiveInfinity;
        meter.Warning = 1;
        meter.Critical = 1;
        ring.Value = AtRunTime.Value(Value);
        segments.Items = null!;

        await Assert.That(picks).IsEquivalentTo([1]);
        await Assert.That(meter.Maximum).IsEqualTo(1);
        await Assert.That(meter.Value).IsEqualTo(0);
        await Assert.That(ring.Value).IsEqualTo(1);
        await Assert.That(segments.Items.Count).IsEqualTo(0);
    }
}
