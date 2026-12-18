// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a property grid makes a heading for each category and the right editor for each property, and reports edits.</summary>
public sealed class PropertyGridTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The reading category.</summary>
    private const string Reading = "Reading";

    /// <summary>The view category.</summary>
    private const string View = "View";

    /// <summary>The number property's name.</summary>
    private const string FontSize = "Font size";

    /// <summary>The text property's name.</summary>
    private const string Title = "Title";

    /// <summary>The toggle property's name.</summary>
    private const string Ruler = "Ruler";

    /// <summary>The choice property's name.</summary>
    private const string Theme = "Theme";

    /// <summary>The read-only property's name.</summary>
    private const string Release = "Release";

    /// <summary>The number property's value.</summary>
    private const double Size = 12.5;

    /// <summary>How far a page key moves a number box with the usual step of 1.</summary>
    private const double StepsPerPage = 10;

    /// <summary>A new size the user types.</summary>
    private const double NewSize = 14;

    /// <summary>The cell of the reading heading.</summary>
    private const int ReadingCell = 0;

    /// <summary>The cell of the number editor.</summary>
    private const int NumberCell = 3;

    /// <summary>The cell of the toggle editor.</summary>
    private const int ToggleCell = 5;

    /// <summary>The cell of the text editor, whose property has no category.</summary>
    private const int TextCell = 7;

    /// <summary>The cell of the view heading.</summary>
    private const int ViewCell = 8;

    /// <summary>The cell of the choice editor.</summary>
    private const int ChoiceCell = 11;

    /// <summary>The cell of the read-only editor.</summary>
    private const int ReadOnlyCell = 13;

    /// <summary>The cells of the sample properties: two per heading and two per property.</summary>
    private const int Cells = 14;

    /// <summary>Checks the grid lists categories in order with a heading each, and each editor holds its property's value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Build_MakesHeadingsAndEditors()
    {
        using var grid = new PropertyGrid { Properties = Items() };
        var rows = (Grid)grid.Children[0];

        await Assert.That(grid.Children.Count).IsEqualTo(1);
        await Assert.That(rows.Children.Count).IsEqualTo(Cells);
        await Assert.That(((Label)rows.Children[ReadingCell]).Text).IsEqualTo(Reading);
        await Assert.That(((Label)rows.Children[ReadingCell]).Kind).IsEqualTo(LabelKind.Heading);
        await Assert.That(rows.Children[ReadingCell + 1]).IsTypeOf<Spacer>();
        await Assert.That(((Label)rows.Children[ViewCell]).Text).IsEqualTo(View);
        await Assert.That(((NumberBox)rows.Children[NumberCell]).Value).IsEqualTo(Size);
        await Assert.That(((NumberBox)rows.Children[NumberCell]).Decimals).IsEqualTo(1);
        await Assert.That(((Switch)rows.Children[ToggleCell]).IsOn).IsTrue();
        await Assert.That(((TextField)rows.Children[TextCell]).Text).IsEqualTo("Guide");
        await Assert.That(((ComboBox)rows.Children[ChoiceCell]).SelectedIndex).IsEqualTo(1);
        await Assert.That(((ComboBox)rows.Children[ChoiceCell]).IsEnabled).IsTrue();
        await Assert.That(((TextField)rows.Children[ReadOnlyCell]).IsReadOnly).IsTrue();
    }

    /// <summary>Checks each editor's edits come out with the property's name and the value written as properties are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Edits_ComeOutWithTheName()
    {
        using var grid = new PropertyGrid { Properties = Items() };
        var edits = new List<PropertyEdit>();
        using var watch = grid.Edited.SubscribeSafe(edits.Add);
        var rows = (Grid)grid.Children[0];

        ((NumberBox)rows.Children[NumberCell]).Change(NewSize);
        ((Switch)rows.Children[ToggleCell]).Toggle();
        ((Switch)rows.Children[ToggleCell]).Toggle();
        ((TextField)rows.Children[TextCell]).Edit("Notes", 0);
        ((ComboBox)rows.Children[ChoiceCell]).Choose(0);

        PropertyEdit[] expected = [new(FontSize, "14"), new(Ruler, "false"), new(Ruler, "true"), new(Title, "Notes"), new(Theme, "Light")];
        await Assert.That(edits).IsEquivalentTo(expected);
    }

    /// <summary>Checks a new list disposes the old editors and makes new ones, and the same list changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewProperties_MakeTheEditorsAgain()
    {
        var items = Items();
        using var grid = new PropertyGrid { Properties = items };
        var edits = 0;
        using var watch = grid.Edited.SubscribeSafe(_ => edits++);
        var first = grid.Children[0];
        var old = (TextField)((Grid)first).Children[TextCell];

        grid.Properties = items;
        var same = grid.Children[0];
        grid.Properties = [new(null!, Title, PropertyKind.Choice, "Missing", null!, false)];
        var rows = (Grid)grid.Children[0];
        var combo = (ComboBox)rows.Children[1];
        grid.Properties = null!;

        await Assert.That(same).IsSameReferenceAs(first);
        await Assert.That(() => old.Edit("Ignored", 0)).Throws<ObjectDisposedException>();
        await Assert.That(edits).IsEqualTo(0);
        await Assert.That(rows.Children.Count).IsEqualTo(1 + 1);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
        await Assert.That(grid.Properties).IsEmpty();
        await Assert.That(PropertyEditors.DecimalsOf("1.123456789")).IsEqualTo(1 + 1 + 1 + 1 + 1 + 1);
        await Assert.That(PropertyEditors.DecimalsOf("12")).IsEqualTo(0);
    }

    /// <summary>Checks a reader names each editor by the label beside it, and a field's hint still names it first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_NamesEditorsByTheirLabels()
    {
        using var grid = new PropertyGrid { Properties = Items() };
        var hinted = new TextField { Placeholder = "Search" };
        var unlabelled = new TextField();
        using var column = new Column();
        column.Add(grid);
        column.Add(hinted);
        column.Add(unlabelled);
        using var driver = new ElementDriver(column, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var rows = (Grid)grid.Children[0];

        await Assert.That(Node(tree, rows.Children[NumberCell]).Name).IsEqualTo(FontSize);
        await Assert.That(Node(tree, rows.Children[ToggleCell]).Name).IsEqualTo(Ruler);
        await Assert.That(Node(tree, rows.Children[TextCell]).Name).IsEqualTo(Title);
        await Assert.That(Node(tree, rows.Children[ChoiceCell]).Name).IsEqualTo(Theme);
        await Assert.That(Node(tree, rows.Children[ReadOnlyCell]).Name).IsEqualTo(Release);
        await Assert.That(Node(tree, hinted).Name).IsEqualTo("Search");
        await Assert.That(Node(tree, unlabelled).Name).IsEqualTo(string.Empty);
        await Assert.That(new NumberBox().PageStep).IsEqualTo(StepsPerPage);
    }

    /// <summary>Draws a property grid into the gallery for review, and checks every editor starts at the same place.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsProperties(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var grid = new PropertyGrid { Properties = Items() };
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-properties.png", grid, cancellationToken);
        var rows = (Grid)grid.Children[0];
        var left = rows.Children[NumberCell].Bounds.X;

        await Assert.That(rows.Children[NumberCell].Bounds.Height).IsGreaterThan(0);
        await Assert.That(rows.Children[TextCell].Bounds.X).IsEqualTo(left);
        await Assert.That(rows.Children[ChoiceCell].Bounds.X).IsEqualTo(left);
    }

    /// <summary>Gets a node of an element.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode Node(ElementAccessibility tree, IElement element) => tree.Get(Id(tree, element))!;

    /// <summary>Gets the id of an element: the place it holds among its shown siblings.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="element">The element.</param>
    /// <returns>The id.</returns>
    private static int Id(ElementAccessibility tree, IElement element)
    {
        if (element.Parent is not IPanel parent)
        {
            return WindowContents.Content(tree).Id;
        }

        var place = 0;
        foreach (var sibling in parent.Children)
        {
            if (sibling == element)
            {
                break;
            }

            place += sibling.IsVisible ? 1 : 0;
        }

        return tree.Get(Id(tree, parent))!.Children[place];
    }

    /// <summary>Gets properties of every kind in three categories, one with no heading, and one read-only.</summary>
    /// <returns>The properties.</returns>
    private static PropertyItem[] Items() =>
    [
        new(Reading, FontSize, PropertyKind.Number, "12.5", [], false),
        new(Reading, Ruler, PropertyKind.Toggle, "true", [], false),
        new(string.Empty, Title, PropertyKind.Text, "Guide", [], false),
        new(View, Theme, PropertyKind.Choice, "Dark", ["Light", "Dark"], false),
        new(View, Release, PropertyKind.Text, "5.1", [], true),
    ];
}
