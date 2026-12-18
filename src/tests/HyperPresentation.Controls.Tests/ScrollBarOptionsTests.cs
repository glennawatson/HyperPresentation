// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the scroll bar options: when the bar shows, how short its thumb gets, and how far the wheel scrolls.</summary>
public sealed class ScrollBarOptionsTests
{
    /// <summary>The side of the viewport.</summary>
    private const int Side = 200;

    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The fields of a long form, or rows of a list.</summary>
    private const int Count = 60;

    /// <summary>A wheel step in device pixels.</summary>
    private const double Step = 10;

    /// <summary>One notch of the wheel.</summary>
    private const int Notch = 1;

    /// <summary>The share of the content a view shows when it overflows.</summary>
    private const double Half = 0.5;

    /// <summary>The share of the content before the view.</summary>
    private const double Quarter = 0.25;

    /// <summary>Verifies when a bar shows for each visibility.</summary>
    /// <param name="visibility">The visibility.</param>
    /// <param name="length">The share of the content that shows.</param>
    /// <param name="expected">Whether the bar shows.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ScrollBarVisibility.Auto, 0.5, true)]
    [Arguments(ScrollBarVisibility.Auto, 1.0, false)]
    [Arguments(ScrollBarVisibility.Always, 1.0, true)]
    [Arguments(ScrollBarVisibility.Always, 0.5, true)]
    [Arguments(ScrollBarVisibility.Hidden, 0.5, false)]
    [Arguments(ScrollBarVisibility.Hidden, 1.0, false)]
    public async Task Shows_FollowsTheVisibility(ScrollBarVisibility visibility, double length, bool expected) =>
        await Assert.That(new ScrollBarOptions(visibility, 0).Shows(length)).IsEqualTo(expected);

    /// <summary>Verifies that the default options show the bar only when the content overflows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_ShowsTheBarWhenNeeded()
    {
        ScrollBarOptions options = default;

        await Assert.That(options.Shows(Half)).IsTrue();
        await Assert.That(options.Shows(1)).IsFalse();
        await Assert.That(options.ThumbSize).IsEqualTo(0);
    }

    /// <summary>Verifies that a scrolled view's step and thumb size cannot be negative or not a number.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="expected">The value kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Step, Step)]
    [Arguments(-Step, 0.0)]
    [Arguments(double.NaN, 0.0)]
    [Arguments(double.PositiveInfinity, 0.0)]
    public async Task ScrollView_KeepsAStepAndThumbSizeThatMakeSense(double value, double expected)
    {
        var view = new ScrollView { ScrollStep = value, ThumbSize = value };

        await Assert.That(view.ScrollStep).IsEqualTo(expected);
        await Assert.That(view.ThumbSize).IsEqualTo(expected);
    }

    /// <summary>Verifies that a list's step and thumb size cannot be negative or not a number.</summary>
    /// <param name="value">The value given.</param>
    /// <param name="expected">The value kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Step, Step)]
    [Arguments(-Step, 0.0)]
    [Arguments(double.NaN, 0.0)]
    [Arguments(double.PositiveInfinity, 0.0)]
    public async Task ListView_KeepsAStepAndThumbSizeThatMakeSense(double value, double expected)
    {
        var list = new ListView { ScrollStep = value, ThumbSize = value, BarVisibility = ScrollBarVisibility.Always };

        await Assert.That(list.ScrollStep).IsEqualTo(expected);
        await Assert.That(list.ThumbSize).IsEqualTo(expected);
        await Assert.That(list.BarVisibility).IsEqualTo(ScrollBarVisibility.Always);
    }

    /// <summary>Verifies that a row view keeps its scroll bar options.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_KeepsItsScrollBarOptions()
    {
        var table = new Table { BarVisibility = ScrollBarVisibility.Hidden, ScrollStep = Step, ThumbSize = Step };

        await Assert.That(table.BarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(table.ScrollStep).IsEqualTo(Step);
        await Assert.That(table.ThumbSize).IsEqualTo(Step);
    }

    /// <summary>Verifies that the wheel scrolls a view by its own step instead of three rows when it has one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsAViewByItsOwnStep()
    {
        var scroll = Form();
        scroll.ScrollStep = Step;
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column, Side, Side);
        _ = driver.Move(scroll.Bounds.X + Near, scroll.Bounds.Y + Near);

        _ = driver.Wheel(-Notch);

        await Assert.That(scroll.Scroll).IsEqualTo(Step);
    }

    /// <summary>Verifies that the wheel scrolls a list by its own step instead of three rows when it has one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsAListByItsOwnStep()
    {
        var list = new ListView { Items = Numbered(), ScrollStep = Step };
        var column = new Column();
        column.Add(list);
        using var driver = new ElementDriver(column, Side, Side);
        _ = driver.Move(list.Bounds.X + Near, list.Bounds.Y + Near);

        _ = driver.Wheel(-Notch);

        await Assert.That(list.Scroll).IsEqualTo(Step);
    }

    /// <summary>Verifies that the wheel scrolls a row view by its own step instead of three rows when it has one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsARowViewByItsOwnStep()
    {
        var table = new Table { ScrollStep = Step, Columns = ["Name"], Rows = Rows() };
        var column = new Column();
        column.Add(table);
        using var driver = new ElementDriver(column, Side, Side);
        _ = driver.Move(table.Bounds.X + Near, table.Bounds.Y + Near);

        _ = driver.Wheel(-Notch);

        await Assert.That(table.RowViewState.Scroll).IsEqualTo(Step);
    }

    /// <summary>Verifies that an always-visible bar is drawn on a list that fits, and a hidden bar is not drawn on one that overflows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_DrawsTheBarByItsVisibility()
    {
        var fits = Paint(new ListView { Items = ["One", "Two"], BarVisibility = ScrollBarVisibility.Always });
        var plain = Paint(new ListView { Items = ["One", "Two"] });
        var overflows = Paint(new ListView { Items = Numbered() });
        var hidden = Paint(new ListView { Items = Numbered(), BarVisibility = ScrollBarVisibility.Hidden });
        var empty = Paint(new ListView { BarVisibility = ScrollBarVisibility.Always });

        await Assert.That(fits).IsNotEqualTo(plain);
        await Assert.That(overflows).IsNotEqualTo(hidden);
        await Assert.That(empty).IsNotEqualTo(Paint(new ListView()));
    }

    /// <summary>Verifies that a thumb size makes the bar's thumb longer than the theme's handle on a very long list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_DrawsALongerThumbWhenAskedTo()
    {
        var usual = Paint(new ListView { Items = Numbered() });
        var longer = Paint(new ListView { Items = Numbered(), ThumbSize = Side >> 1 });

        await Assert.That(usual).IsNotEqualTo(longer);
    }

    /// <summary>Verifies that a scrolled view draws its bars by their visibility.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollView_DrawsTheBarsByTheirVisibility()
    {
        var usual = Paint(Form());
        var hidden = Paint(Form(ScrollBarVisibility.Hidden));
        var always = Paint(Short(ScrollBarVisibility.Always));
        var short_ = Paint(Short(ScrollBarVisibility.Auto));
        var thick = Paint(Form(ScrollBarVisibility.Auto, Side >> 1));

        await Assert.That(usual).IsNotEqualTo(hidden);
        await Assert.That(always).IsNotEqualTo(short_);
        await Assert.That(usual).IsNotEqualTo(thick);
    }

    /// <summary>Verifies that a table draws its bar by its visibility.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_DrawsTheBarByItsVisibility()
    {
        var usual = Paint(new Table { Columns = ["Name"], Rows = Rows() });
        var hidden = Paint(new Table { Columns = ["Name"], Rows = Rows(), BarVisibility = ScrollBarVisibility.Hidden });
        var always = Paint(new Table { Columns = ["Name"], BarVisibility = ScrollBarVisibility.Always });
        var empty = Paint(new Table { Columns = ["Name"] });

        await Assert.That(usual).IsNotEqualTo(hidden);
        await Assert.That(always).IsNotEqualTo(empty);
    }

    /// <summary>Verifies that a scroll span keeps the share it was given and the direction of its bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollSpan_HoldsTheShareAndTheDirection()
    {
        var span = new ScrollSpan(Quarter, Half, true);

        await Assert.That(span.Start).IsEqualTo(Quarter);
        await Assert.That(span.Length).IsEqualTo(Half);
        await Assert.That(span.IsVertical).IsTrue();
        await Assert.That(span with { IsVertical = false }).IsNotEqualTo(span);
    }

    /// <summary>Paints an element in a column and gives a signature of the frame.</summary>
    /// <param name="element">The element.</param>
    /// <returns>A hash of every pixel.</returns>
    private static int Paint(IElement element)
    {
        var column = new Column();
        column.Add(element);
        using var driver = new ElementDriver(column, Side, Side);
        driver.Paint();
        var hash = default(HashCode);
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                hash.Add(driver.Frame.Pixel(x, y));
            }
        }

        return hash.ToHashCode();
    }

    /// <summary>Makes a long form.</summary>
    /// <returns>The scrolled view.</returns>
    private static ScrollView Form() => Form(ScrollBarVisibility.Auto);

    /// <summary>Makes a long form with a bar visibility.</summary>
    /// <param name="visibility">The visibility.</param>
    /// <returns>The scrolled view.</returns>
    private static ScrollView Form(ScrollBarVisibility visibility) => Form(visibility, 0);

    /// <summary>Makes a long form with a bar visibility and thumb size.</summary>
    /// <param name="visibility">The visibility.</param>
    /// <param name="thumb">The shortest thumb.</param>
    /// <returns>The scrolled view.</returns>
    private static ScrollView Form(ScrollBarVisibility visibility, double thumb)
    {
        var scroll = new ScrollView { Grow = 1, BarVisibility = visibility, ThumbSize = thumb };
        for (var i = 0; i < Count; i++)
        {
            scroll.Add(new TextField { Placeholder = $"Field {i}" });
        }

        return scroll;
    }

    /// <summary>Makes a form that fits its view.</summary>
    /// <param name="visibility">The visibility.</param>
    /// <returns>The scrolled view.</returns>
    private static ScrollView Short(ScrollBarVisibility visibility)
    {
        var scroll = new ScrollView { Grow = 1, BarVisibility = visibility };
        scroll.Add(new TextField { Placeholder = "Only" });
        return scroll;
    }

    /// <summary>Makes numbered rows.</summary>
    /// <returns>The rows.</returns>
    private static string[] Numbered()
    {
        var items = new string[Count];
        for (var i = 0; i < Count; i++)
        {
            items[i] = $"Item {i}";
        }

        return items;
    }

    /// <summary>Makes numbered table rows.</summary>
    /// <returns>The rows.</returns>
    private static List<IReadOnlyList<string>> Rows()
    {
        var rows = new List<IReadOnlyList<string>>();
        for (var i = 0; i < Count; i++)
        {
            rows.Add([$"Row {i}"]);
        }

        return rows;
    }
}
