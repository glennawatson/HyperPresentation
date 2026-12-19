// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.SampleControls;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a control with named places for elements, filled from a layout and from C#.</summary>
public sealed class ElementSlotsTests
{
    /// <summary>The width of the window.</summary>
    private const int Width = 300;

    /// <summary>The height of the window.</summary>
    private const int Height = 200;

    /// <summary>The level the layout gives.</summary>
    private const int Level = 2;

    /// <summary>Verifies a layout's elements stand in the places it names, and work there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_FillsTheNamedPlaces()
    {
        var view = new SectionedView();
        using var driver = new ElementDriver(view.Content, Width, Height);
        var page = view.Page;
        var clicks = 0;
        using var watch = view.Done.Clicked.SubscribeSafe(_ => clicks++);
        driver.Paint();
        driver.Click(view.Done);

        await Assert.That(page.Header).IsSameReferenceAs(view.Title);
        await Assert.That(page.Sections.Children[0]).IsSameReferenceAs(view.First);
        await Assert.That(page.Sections.Children.Count).IsEqualTo(1 + 1);
        await Assert.That(page.Levels[0].Level).IsEqualTo(Level);
        await Assert.That(view.First.Bounds.Y).IsGreaterThanOrEqualTo(view.Title.Bounds.Bottom);
        await Assert.That(view.Done.Bounds.Y).IsGreaterThan(view.First.Bounds.Bottom);
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies the fluent methods fill the same places.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FluentMethods_FillTheNamedPlaces()
    {
        var header = new Label();
        var first = new Label();
        var second = new Label();
        var done = new Button();
        var picker = new LevelPicker();
        using var page = new SectionedPage().Header(header).Sections(first, second).Actions(done).Levels(picker);

        await Assert.That(page.Header).IsSameReferenceAs(header);
        await Assert.That(page.Sections.Children[1]).IsSameReferenceAs(second);
        await Assert.That(page.Actions.Children[0]).IsSameReferenceAs(done);
        await Assert.That(page.Levels[0]).IsSameReferenceAs(picker);
        picker.Dispose();
    }

    /// <summary>Verifies another element takes the place of the one held, none empties it, and one that is in use is refused with nothing changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Swap_KeepsThePlace()
    {
        using var row = new Row();
        using var before = new Label();
        using var used = new Label();
        using var other = new Row();
        other.Add(used);
        Label? held = null;
        Panels.Swap(row, ref held, before);
        var after = new Label();
        row.Add(after);
        var next = new Label();
        Panels.Swap(row, ref held, next);
        Panels.Swap(row, ref held, next);
        var refused = held;

        await Assert.That(row.Children[0]).IsSameReferenceAs(next);
        await Assert.That(row.Children[1]).IsSameReferenceAs(after);
        await Assert.That(row.Children.Count).IsEqualTo(1 + 1);
        await Assert.That(before.ElementState.Parent).IsNull();
        await Assert.That(() => Panels.Swap(row, ref refused, used)).Throws<InvalidOperationException>();
        await Assert.That(refused).IsSameReferenceAs(next);
        await Assert.That(row.Children.Count).IsEqualTo(1 + 1);

        Panels.Swap(row, ref held, null);

        await Assert.That(held).IsNull();
        await Assert.That(row.Children[0]).IsSameReferenceAs(after);
        next.Dispose();
    }
}
