// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the step choosers: a rating, an item spinner, a pager and a scroll bar on its own.</summary>
public sealed class ElementChoicesTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 640;

    /// <summary>The window's height.</summary>
    private const int Height = 480;

    /// <summary>A score of three stars.</summary>
    private const int Three = 3;

    /// <summary>The number of pages a long pager has.</summary>
    private const int ManyPages = 20;

    /// <summary>A page in the middle of a long pager.</summary>
    private const int MiddlePage = 10;

    /// <summary>The number of pages a short pager has.</summary>
    private const int FewPages = 4;

    /// <summary>The whole a scroll bar covers.</summary>
    private const double Whole = 1_000;

    /// <summary>How much of it the view shows.</summary>
    private const double View = 100;

    /// <summary>A share across a control.</summary>
    private const double Most = 0.9;

    /// <summary>Gets the sizes in the spinner's list.</summary>
    private static string[] Sizes { get; } = ["Small", "Medium", "Large", "Larger"];

    /// <summary>Checks a rating chosen by clicks and keys, cleared by choosing its score again, and still when read only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rating_ChoosesByClickAndKey()
    {
        var rating = new Rating { Text = "Your rating" };
        using var driver = new ElementDriver(rating, Width, Height);
        var chosen = new List<int>();
        using var watch = rating.ValueChanged.SubscribeSafe(chosen.Add);
        var third = rating.Bounds.X + (ChoicePainter.StarSide(driver.Host.Look) * Three) - 1;

        driver.ClickAt(third, ElementDriver.MiddleY(rating));
        var clicked = rating.Value;
        driver.ClickAt(third, ElementDriver.MiddleY(rating));
        var cleared = rating.Value;
        driver.Host.Focus(rating);
        _ = driver.Key(Key.End);
        var end = rating.Value;
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Home);
        var home = rating.Value;
        _ = driver.Key(Key.Up);
        var unused = driver.Key(Key.Enter);
        rating.IsReadOnly = true;
        rating.Choose(Three);

        await Assert.That(clicked).IsEqualTo(Three);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(end).IsEqualTo(rating.Maximum);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(rating.Value).IsEqualTo(1);
        await Assert.That(unused).IsFalse();
        await Assert.That(chosen).IsEquivalentTo([Three, 0, rating.Maximum, rating.Maximum - 1, 0, 1]);
        await Assert.That(ElementKinds.Role(rating)).IsEqualTo(AccessibleRole.Slider);
        await Assert.That(ElementKinds.NameOf(rating)).IsEqualTo("Your rating");
        await Assert.That(ElementKinds.ValueOf(rating)).IsEqualTo(1);
        await Assert.That(ElementKinds.States(rating)).IsEqualTo(AccessibleStates.Horizontal | AccessibleStates.ReadOnly);
    }

    /// <summary>Checks a rating keeps its score within its stars, lights the stars under the pointer and draws in each state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rating_KeepsScoreAndLightsStars()
    {
        var rating = new Rating { Maximum = AtRunTime.Value(ManyPages), Value = ManyPages };
        using var driver = new ElementDriver(rating, Width, Height);
        var most = rating.Maximum;
        rating.Maximum = Three;
        var kept = rating.Value;
        rating.Value = AtRunTime.Value(-1);
        var none = rating.Value;
        _ = driver.Move(rating.Bounds.X + 1, ElementDriver.MiddleY(rating));
        var lit = rating.HoverStar;
        var same = driver.Move(rating.Bounds.X + 1 + 1, ElementDriver.MiddleY(rating));
        driver.Host.Focus(rating);
        driver.Host.FocusVisible = true;
        driver.Paint();
        _ = driver.Leave();
        rating.IsEnabled = false;
        rating.Change(1);
        driver.Paint();

        await Assert.That(most).IsEqualTo(Rating.MostStars);
        await Assert.That(kept).IsEqualTo(Three);
        await Assert.That(none).IsEqualTo(0);
        await Assert.That(lit).IsEqualTo(1);
        await Assert.That(same).IsFalse();
        await Assert.That(rating.HoverStar).IsEqualTo(0);
        await Assert.That(rating.Value).IsEqualTo(0);
        await Assert.That(ChoicePainter.StarAt(driver.Host.Look, rating.Bounds, Three, rating.Bounds.X - 1)).IsEqualTo(0);
    }

    /// <summary>Checks an item spinner steps with its arrows, keys and typed letters, and wraps when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemSpinner_StepsThroughItems()
    {
        var spinner = new ItemSpinner { Items = Sizes, Text = "Size" };
        using var driver = new ElementDriver(spinner, Width, Height);
        var chosen = new List<int>();
        using var watch = spinner.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        var stepper = StepperPainter.Bounds(driver.Host.Look, spinner.Bounds);
        var nothing = spinner.SelectedItem;

        driver.ClickAt(ElementDriver.MiddleX(spinner) - stepper.Width, ElementDriver.MiddleY(spinner));
        driver.ClickAt(stepper.X + 1, stepper.Bottom - 1);
        var down = spinner.SelectedItem;
        driver.Host.Focus(spinner);
        _ = driver.Key(Key.End);
        _ = driver.Key(Key.Down);
        var stopped = spinner.SelectedIndex;
        spinner.IsWrapping = true;
        _ = driver.Key(Key.Down);
        var wrapped = spinner.SelectedIndex;
        _ = driver.Key(Key.Up);
        driver.Type("m");
        var typed = spinner.SelectedItem;
        driver.Type("z");
        _ = driver.Key(Key.Home);
        var unused = driver.Key(Key.Left);

        await Assert.That(nothing).IsEmpty();
        await Assert.That(down).IsEqualTo(Sizes[1]);
        await Assert.That(stopped).IsEqualTo(Sizes.Length - 1);
        await Assert.That(wrapped).IsEqualTo(0);
        await Assert.That(typed).IsEqualTo(Sizes[1]);
        await Assert.That(spinner.SelectedIndex).IsEqualTo(0);
        await Assert.That(unused).IsFalse();
        await Assert.That(chosen).IsEquivalentTo([0, 1, Sizes.Length - 1, 0, Sizes.Length - 1, 1, 0]);
        await Assert.That(ElementKinds.Role(spinner)).IsEqualTo(AccessibleRole.SpinButton);
        await Assert.That(ElementKinds.NameOf(spinner)).IsEqualTo("Size");
        await Assert.That(ElementKinds.ValueOf(spinner)).IsEqualTo(Sizes[0]);
    }

    /// <summary>Checks an item spinner with no items or with fewer items, and one that is turned off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemSpinner_KeepsChoiceWithinItems()
    {
        var spinner = new ItemSpinner { Columns = AtRunTime.Value(0) };
        using var driver = new ElementDriver(spinner, Width, Height);
        spinner.Step(1);
        var empty = spinner.SelectedIndex;
        var letter = new System.Text.Rune('a');
        var typedEmpty = ElementChoices.Type(spinner, letter);
        spinner.Items = Sizes;
        spinner.SelectedIndex = Sizes.Length - 1;
        spinner.Items = [Sizes[0]];
        var kept = spinner.SelectedIndex;
        spinner.Items = null!;
        spinner.IsEnabled = false;
        spinner.Choose(0);
        driver.Paint();

        await Assert.That(empty).IsEqualTo(-1);
        await Assert.That(typedEmpty).IsFalse();
        await Assert.That(kept).IsEqualTo(0);
        await Assert.That(spinner.SelectedIndex).IsEqualTo(-1);
        await Assert.That(spinner.Columns).IsEqualTo(1);
        await Assert.That(ElementChoices.Type(new Label(), letter)).IsFalse();
    }

    /// <summary>Checks a pager goes to pages by its arrows, numbers and keys, and ignores a gap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pager_GoesToPages()
    {
        var pager = new Pager { PageCount = ManyPages, Text = "Results" };
        using var driver = new ElementDriver(pager, Width, Height);
        var look = driver.Host.Look;
        var pitch = ChoicePainter.SlotWidth(look, ManyPages) + look.Metrics.Line;
        var pages = new List<int>();
        using var watch = pager.PageChanged.SubscribeSafe(pages.Add);
        double Slot(int index) => pager.Bounds.X + (pitch * index) + 1;

        driver.ClickAt(Slot(PagerSlots.Most - 1), ElementDriver.MiddleY(pager));
        driver.ClickAt(Slot(1 + 1 + 1), ElementDriver.MiddleY(pager));
        driver.ClickAt(Slot(1 + 1 + 1 + 1 + 1 + 1), ElementDriver.MiddleY(pager));
        var gap = pager.Page;
        driver.ClickAt(Slot(0), ElementDriver.MiddleY(pager));
        driver.ClickAt(pager.Bounds.Right + 1, ElementDriver.MiddleY(pager));
        driver.Host.Focus(pager);
        _ = driver.Key(Key.End);
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Home);
        _ = driver.Key(Key.Right);
        var unused = driver.Key(Key.Up);

        await Assert.That(gap).IsEqualTo(Three);
        await Assert.That(pager.Page).IsEqualTo(1 + 1);
        await Assert.That(unused).IsFalse();
        await Assert.That(pages).IsEquivalentTo([1 + 1, Three, 1 + 1, ManyPages, ManyPages - 1, 1, 1 + 1]);
        await Assert.That(ElementKinds.Role(pager)).IsEqualTo(AccessibleRole.SpinButton);
        await Assert.That(ElementKinds.NameOf(pager)).IsEqualTo("Results");
        await Assert.That(ElementKinds.ValueOf(pager)).IsEqualTo(1 + 1);
        await Assert.That(ElementKinds.States(pager)).IsEqualTo(AccessibleStates.Horizontal);
    }

    /// <summary>Checks a pager lights the slot under the pointer, keeps its page when its pages shrink, and draws in each state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pager_LightsSlotsAndKeepsPage()
    {
        var pager = new Pager { PageCount = ManyPages, Page = MiddlePage };
        using var driver = new ElementDriver(pager, Width, Height);
        _ = driver.Move(pager.Bounds.X + 1, ElementDriver.MiddleY(pager));
        var lit = pager.HoverSlot;
        var same = driver.Move(pager.Bounds.X + 1 + 1, ElementDriver.MiddleY(pager));
        driver.Host.Focus(pager);
        driver.Host.FocusVisible = true;
        driver.Paint();
        _ = driver.Leave();
        pager.PageCount = FewPages;
        var kept = pager.Page;
        pager.PageCount = AtRunTime.Value(0);
        pager.IsEnabled = false;
        pager.GoTo(1 + 1);
        driver.Paint();

        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(same).IsFalse();
        await Assert.That(pager.HoverSlot).IsEqualTo(-1);
        await Assert.That(kept).IsEqualTo(FewPages);
        await Assert.That(pager.PageCount).IsEqualTo(1);
        await Assert.That(pager.Page).IsEqualTo(1);
    }

    /// <summary>Checks the pager's slots at the start, middle and end of a long run, and for a short run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PagerSlots_ShowEndsAndCurrent()
    {
        var slots = new int[PagerSlots.Most];

        var few = PagerSlots.Fill(1, FewPages, slots);
        int[] fewSlots = [.. slots.AsSpan(0, few)];
        _ = PagerSlots.Fill(1, ManyPages, slots);
        int[] start = [.. slots];
        _ = PagerSlots.Fill(MiddlePage, ManyPages, slots);
        int[] middle = [.. slots];
        _ = PagerSlots.Fill(ManyPages, ManyPages, slots);
        int[] end = [.. slots];

        await Assert.That(fewSlots).IsEquivalentTo([PagerSlots.Previous, 1, 1 + 1, Three, FewPages, PagerSlots.Next]);
        await Assert.That(start).IsEquivalentTo([PagerSlots.Previous, 1, 1 + 1, Three, FewPages, FewPages + 1, PagerSlots.Gap, ManyPages, PagerSlots.Next]);
        await Assert.That(middle).IsEquivalentTo([PagerSlots.Previous, 1, PagerSlots.Gap, MiddlePage - 1, MiddlePage, MiddlePage + 1, PagerSlots.Gap, ManyPages, PagerSlots.Next]);
        await Assert.That(end).IsEquivalentTo([PagerSlots.Previous, 1, PagerSlots.Gap, ManyPages - FewPages, ManyPages - Three, ManyPages - 1 - 1, ManyPages - 1, ManyPages, PagerSlots.Next]);
    }

    /// <summary>Checks a scroll bar pages when its track is pressed, follows a dragged thumb and moves with keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBar_PagesDragsAndSteps()
    {
        var bar = new ScrollBar { Maximum = Whole, ViewportSize = View, IsVertical = true, Height = Height };
        using var driver = new ElementDriver(bar, Width, Height);
        var moves = new List<double>();
        using var watch = bar.ValueChanged.SubscribeSafe(moves.Add);
        var x = ElementDriver.MiddleX(bar);

        _ = driver.Down(x, bar.Bounds.Y + (bar.Bounds.Height * Most));
        _ = driver.Up(x, bar.Bounds.Y + (bar.Bounds.Height * Most));
        var paged = bar.Value;
        var thumb = ScrollPainter.ThumbBounds(driver.Host.Look, bar.Bounds, bar.StartShare, bar.LengthShare, true);
        _ = driver.Down(x, thumb.Y + 1);
        _ = driver.Move(x, bar.Bounds.Bottom);
        var dragged = bar.Value;
        _ = driver.Up(x, bar.Bounds.Bottom);
        driver.Host.Focus(bar);
        _ = driver.Key(Key.Home);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.PageDown);
        _ = driver.Key(Key.PageUp);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.End);
        var unused = driver.Key(Key.Enter);

        await Assert.That(paged).IsEqualTo(View);
        await Assert.That(dragged).IsEqualTo(bar.Most);
        await Assert.That(bar.Value).IsEqualTo(bar.Most);
        await Assert.That(unused).IsFalse();
        await Assert.That(moves).IsEquivalentTo([View, bar.Most, 0, 1, 1 + View, 1, 0, bar.Most]);
        await Assert.That(ElementKinds.Role(bar)).IsEqualTo(AccessibleRole.ScrollBar);
        await Assert.That(ElementKinds.ValueOf(bar)).IsEqualTo(bar.Most);
        await Assert.That(ElementKinds.States(bar)).IsEqualTo(AccessibleStates.Vertical);
    }

    /// <summary>Checks pressing a scroll bar's track before its thumb pages back, and a click beside a pager's slots does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Track_BeforeTheThumb_PagesBack()
    {
        var bar = new ScrollBar { Maximum = Whole, ViewportSize = View, Value = Whole, IsVertical = true, Height = Height };
        var pager = new Pager { PageCount = ManyPages, Page = MiddlePage };
        using var column = new Row();
        column.Add(bar);
        column.Add(pager);
        using var driver = new ElementDriver(column, Width, Height);
        var look = driver.Host.Look;
        var before = bar.Value;

        _ = driver.Down(ElementDriver.MiddleX(bar), bar.Bounds.Y + 1);
        _ = driver.Up(ElementDriver.MiddleX(bar), bar.Bounds.Y + 1);
        _ = ElementChoices.Click(look, pager, pager.Bounds.Right + Width, ElementDriver.MiddleY(pager));

        await Assert.That(bar.Value).IsEqualTo(before - View);
        await Assert.That(pager.Page).IsEqualTo(MiddlePage);
    }

    /// <summary>Checks the states a reader hears for each chooser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StatesOf_NameTheDirectionAndReadOnly()
    {
        await Assert.That(ElementChoices.StatesOf(new Rating { IsReadOnly = true })).IsEqualTo(AccessibleStates.Horizontal | AccessibleStates.ReadOnly);
        await Assert.That(ElementChoices.StatesOf(new Rating())).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(ElementChoices.StatesOf(new Pager())).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(ElementChoices.StatesOf(new ScrollBar())).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(ElementChoices.StatesOf(new ScrollBar { IsVertical = true })).IsEqualTo(AccessibleStates.Vertical);
        await Assert.That(ElementChoices.StatesOf(new ItemSpinner())).IsEqualTo(AccessibleStates.None);
    }

    /// <summary>Checks a scroll bar across, one with nothing to scroll, and the limits it keeps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBar_KeepsWithinItsWhole()
    {
        var bar = new ScrollBar { ViewportSize = double.NaN, Step = 0, Value = double.PositiveInfinity };
        using var column = new Column();
        column.Add(bar);
        using var driver = new ElementDriver(column, Width, Height);
        var across = bar.Bounds.Width;
        var page = bar.PageStep;
        _ = driver.Down(bar.Bounds.X + 1, ElementDriver.MiddleY(bar));
        _ = driver.Up(bar.Bounds.X + 1, ElementDriver.MiddleY(bar));
        _ = driver.Down(bar.Bounds.Right - 1, ElementDriver.MiddleY(bar));
        _ = driver.Move(bar.Bounds.X, ElementDriver.MiddleY(bar));
        bar.Maximum = double.NaN;
        var share = bar.LengthShare;
        var start = bar.StartShare;
        bar.Grip = 0;
        var noTravel = ElementChoices.Drag(driver.Host.Look, bar, bar.Bounds.Right, 0);
        bar.Grip = double.NaN;
        var released = ElementChoices.Drag(driver.Host.Look, bar, 0, 0);
        bar.IsEnabled = false;
        bar.Change(1);

        await Assert.That(across).IsEqualTo((double)Width);
        await Assert.That(page).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1);
        await Assert.That(share).IsEqualTo(1);
        await Assert.That(start).IsEqualTo(0);
        await Assert.That(noTravel).IsTrue();
        await Assert.That(released).IsFalse();
        await Assert.That(bar.Value).IsEqualTo(0);
        await Assert.That(ElementKinds.States(bar)).IsEqualTo(AccessibleStates.Horizontal);
    }

    /// <summary>Checks a scroll bar in a box larger than it needs keeps the look's bar thickness, centred across the box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBar_KeepsTheLooksThickness()
    {
        var across = new ScrollBar { Height = View };
        var down = new ScrollBar { IsVertical = true, Width = View };
        using var row = new Row();
        row.Add(across);
        row.Add(down);
        using var driver = new ElementDriver(row, Width, Height);
        var thick = driver.Host.Look.Metrics.ScrollBarWidth;

        var acrossBar = ElementChoices.BarOf(driver.Host.Look, across);
        var downBar = ElementChoices.BarOf(driver.Host.Look, down);
        driver.Paint();

        await Assert.That(acrossBar.Height).IsEqualTo((double)thick);
        await Assert.That(acrossBar.Y).IsGreaterThan(across.Bounds.Y);
        await Assert.That(downBar.Width).IsEqualTo((double)thick);
        await Assert.That(downBar.X).IsGreaterThan(down.Bounds.X);
    }

    /// <summary>
    /// Checks the rating painter draws and measures no more stars than a rating holds, whatever count a caller passes. The public
    /// member fuzz test passed the largest count, and the frame queued stars until the test host ran out of memory.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RatingPainter_DrawsNoMoreStarsThanARatingHolds()
    {
        const uint Background = 0xFF000000;
        using var frame = new CpuFrame(Width, Height);
        var look = TestLook.For(frame.Shapes);
        var most = ChoicePainter.MeasureRating(look, Rating.MostStars);
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(Background);
            ChoicePainter.Rating(pass, look, new(0, 0, Width, most.Height), int.MaxValue, int.MaxValue, 0, ControlState.None);
        }

        var pitch = most.Width / Rating.MostStars;
        var middle = (int)most.Height >> 1;

        await Assert.That(ChoicePainter.MeasureRating(look, int.MaxValue)).IsEqualTo(most);
        await Assert.That(ChoicePainter.StarAt(look, new(0, 0, Width, most.Height), int.MaxValue, Width)).IsEqualTo(Rating.MostStars);
        await Assert.That(frame.Pixel((int)pitch >> 1, middle)).IsNotEqualTo(Background);
        await Assert.That(frame.Pixel((int)(most.Width + pitch), middle)).IsEqualTo(Background);
    }

    /// <summary>
    /// Checks a pager's slots stay within the most a pager shows for the largest page counts and pages outside the count. The public
    /// member fuzz test found that the largest count wrapped the page loop past the end of the slots.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="count">The number of pages.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MaxValue, int.MaxValue)]
    [Arguments(int.MinValue, int.MaxValue)]
    [Arguments(int.MaxValue - 2, int.MaxValue)]
    [Arguments(int.MaxValue, Three)]
    [Arguments(0, 0)]
    [Arguments(1, int.MinValue)]
    public async Task PagerSlots_StayWithinTheMostShown(int page, int count)
    {
        var slots = new int[PagerSlots.Most];

        var written = PagerSlots.Fill(page, count, slots);

        await Assert.That(written).IsLessThanOrEqualTo(PagerSlots.Most);
        await Assert.That(slots[0]).IsEqualTo(PagerSlots.Previous);
        await Assert.That(slots[written - 1]).IsEqualTo(PagerSlots.Next);
    }

    /// <summary>Checks the family leaves other kinds alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKinds_AreLeftAlone()
    {
        var label = new Label();
        using var driver = new ElementDriver(label, Width, Height);
        var look = driver.Host.Look;
        ElementChoices.Leave(label);

        await Assert.That(ElementChoices.Measure(look, label)).IsNull();
        await Assert.That(ElementChoices.Click(look, label, 0, 0)).IsFalse();
        await Assert.That(ElementChoices.Key(label, Key.Up)).IsFalse();
        await Assert.That(ElementChoices.Hover(look, label, 0)).IsFalse();
        await Assert.That(ElementChoices.RoleOf(label)).IsNull();
        await Assert.That(ElementChoices.NameOf(label)).IsNull();
        await Assert.That(ElementChoices.ValueOf(label)).IsNull();
        await Assert.That(ElementChoices.StatesOf(label)).IsEqualTo(AccessibleStates.None);
        await Assert.That(ElementChoices.NameOf(new ScrollBar())).IsNull();
        await Assert.That(ElementChoices.Click(look, new ScrollBar(), 0, 0)).IsTrue();
    }

    /// <summary>Draws every step chooser in the soft light scheme and writes the picture.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsChoosers(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var root = new Column();
        root.Add(new Rating { Value = Three });
        root.Add(new Rating { Value = 1, IsEnabled = false });
        root.Add(new ItemSpinner { Items = Sizes, SelectedIndex = 1 });
        root.Add(new Pager { PageCount = ManyPages, Page = MiddlePage });
        root.Add(new Pager { PageCount = FewPages, Page = 1 });
        root.Add(new ScrollBar { Maximum = Whole, ViewportSize = View, Value = View });
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-choosers.png", root, cancellationToken);

        foreach (var child in root.Children)
        {
            await Assert.That(child.Bounds.Height).IsGreaterThan(0);
        }
    }
}
