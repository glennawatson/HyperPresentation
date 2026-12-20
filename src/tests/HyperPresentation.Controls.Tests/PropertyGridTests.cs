// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Controls.Tests.PropertySamples;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a property grid shows an object's properties with the right editors, writes edits to it and follows its changes.</summary>
public sealed class PropertyGridTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>A new size the user gives.</summary>
    private const double NewSize = 14;

    /// <summary>The stars the user gives.</summary>
    private const int Stars = 4;

    /// <summary>A page.</summary>
    private const int Page = 42;

    /// <summary>A page as a user types it, with zeros in front.</summary>
    private const string TypedPage = "0042";

    /// <summary>Verifies each property of an object is listed under its heading, by the name its attributes or its own words give.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Target_ListsItsPropertiesUnderTheirHeadings()
    {
        using var grid = new PropertyGrid { Target = new ReaderSettings() };
        var labels = ((Grid)grid.Children[0]).Children.OfType<Label>().ToArray();

        await Assert.That(labels.Where(static label => label.Kind == LabelKind.Heading).Select(static label => label.Text)).IsEquivalentTo(["View", ReaderSettings.Reading]);
        await Assert.That(labels.Where(static label => label.Kind != LabelKind.Heading).Select(static label => label.Text))
            .IsEquivalentTo(["Colours", .. "Title,Stars,Due,Reminder,Break,Stopped at,Language,Release,Font size,Reading ruler".Split(',')]);
        await Assert.That(Editor(grid, nameof(ReaderSettings.FontSize)).ToolTip).IsEqualTo("How large the words are.");
    }

    /// <summary>Verifies each kind of property has the editor that fits it, holding its value and its limits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Target_HasAnEditorForEachKindOfProperty()
    {
        using var grid = new PropertyGrid { Target = new ReaderSettings { StoppedAt = Page, Break = TimeSpan.FromMinutes(1) } };
        var size = (NumberBox)Editor(grid, nameof(ReaderSettings.FontSize));
        var theme = (ComboBox)Editor(grid, nameof(ReaderSettings.Theme));
        var stars = (Rating)Editor(grid, nameof(ReaderSettings.Stars));
        var title = (TextField)Editor(grid, nameof(ReaderSettings.Title));

        using (Assert.Multiple())
        {
            await Assert.That(SetValues.Line(size.Value, size.Decimals, size.Minimum, size.Maximum)).IsEqualTo("12.5 1 6 48");
            await Assert.That(theme.Items).IsEquivalentTo(["Paper white", "Soft dark"]);
            await Assert.That(theme.SelectedIndex).IsEqualTo(1);
            await Assert.That(((Switch)Editor(grid, nameof(ReaderSettings.Ruler))).IsOn).IsTrue();
            await Assert.That(stars.Maximum).IsEqualTo(ReaderSettings.MostStars);
            await Assert.That(title.Text).IsEqualTo("Guide");
            await Assert.That(title.MaxLength).IsEqualTo(ReaderSettings.LongestTitle);
            await Assert.That(((DatePicker)Editor(grid, nameof(ReaderSettings.Due))).Date).IsNull();
            await Assert.That(((TimePicker)Editor(grid, nameof(ReaderSettings.Reminder))).Time).IsEqualTo(TimeOnly.MinValue);
            await Assert.That(((TextField)Editor(grid, nameof(ReaderSettings.Break))).Text).IsEqualTo("00:01:00");
            await Assert.That(((TextField)Editor(grid, nameof(ReaderSettings.StoppedAt))).Text).IsEqualTo("42");
            await Assert.That(((ComboBox)Editor(grid, nameof(ReaderSettings.Language))).Items).IsEquivalentTo(["en", "fr"]);
            await Assert.That(((TextField)Editor(grid, nameof(ReaderSettings.Release))).IsReadOnly).IsTrue();
        }
    }

    /// <summary>Verifies each edit is written to the object as its own type, and the property is named once it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Edits_AreWrittenToTheTarget()
    {
        var settings = new ReaderSettings { StoppedAt = Page };
        using var grid = new PropertyGrid { Target = settings };
        var edited = new List<string>();
        using var watch = grid.Edited.SubscribeSafe(property => edited.Add(property.Name));

        ((NumberBox)Editor(grid, nameof(ReaderSettings.FontSize))).Change(NewSize);
        ((Switch)Editor(grid, nameof(ReaderSettings.Ruler))).Toggle();
        ((ComboBox)Editor(grid, nameof(ReaderSettings.Theme))).Choose(0);
        ((Rating)Editor(grid, nameof(ReaderSettings.Stars))).Choose(Stars);
        ((TextField)Editor(grid, nameof(ReaderSettings.Title))).Edit("Notes", 0);
        ((TextField)Editor(grid, nameof(ReaderSettings.Break))).Edit("00:05", 0);
        ((TextField)Editor(grid, nameof(ReaderSettings.StoppedAt))).Edit(string.Empty, 0);
        ((ComboBox)Editor(grid, nameof(ReaderSettings.Language))).Choose(1);

        using (Assert.Multiple())
        {
            await Assert.That(SetValues.Line(settings.FontSize, settings.Ruler, settings.Theme, settings.Stars, settings.Title, settings.Break, settings.Language))
                .IsEqualTo("14 False Light 4 Notes 00:05:00 fr");
            await Assert.That(settings.StoppedAt).IsNull();
            await Assert.That(edited).IsEquivalentTo([
                nameof(ReaderSettings.FontSize),
                nameof(ReaderSettings.Ruler),
                nameof(ReaderSettings.Theme),
                nameof(ReaderSettings.Stars),
                nameof(ReaderSettings.Title),
                nameof(ReaderSettings.Break),
                nameof(ReaderSettings.StoppedAt),
                nameof(ReaderSettings.Language),
            ]);
        }
    }

    /// <summary>Verifies an editor follows the changes the app makes, and that typing is not written over by the value it makes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TargetChanges_AreShown()
    {
        var settings = new ReaderSettings();
        using var grid = new PropertyGrid { Target = settings };
        var page = (TextField)Editor(grid, nameof(ReaderSettings.StoppedAt));

        settings.FontSize = NewSize;
        settings.Stars = Stars;
        page.Edit(TypedPage, 1);

        await Assert.That(((NumberBox)Editor(grid, nameof(ReaderSettings.FontSize))).Value).IsEqualTo(NewSize);
        await Assert.That(((Rating)Editor(grid, nameof(ReaderSettings.Stars))).Value).IsEqualTo(Stars);
        await Assert.That(page.Text).IsEqualTo(TypedPage);
        await Assert.That(settings.StoppedAt).IsEqualTo(Page);
    }

    /// <summary>Verifies text that is no value of the property's type changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextThatIsNoValue_ChangesNothing()
    {
        var settings = new ReaderSettings { StoppedAt = Page };
        using var grid = new PropertyGrid { Target = settings };

        ((TextField)Editor(grid, nameof(ReaderSettings.StoppedAt))).Edit("soon", 0);
        ((TextField)Editor(grid, nameof(ReaderSettings.Break))).Edit("a while", 0);

        await Assert.That(settings.StoppedAt).IsEqualTo(Page);
        await Assert.That(settings.Break).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies a property that keeps another value than it is given shows the one it kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AValueThePropertyChanges_IsShownAsKept()
    {
        var kept = 0;
        using var grid = new PropertyGrid { Properties = [new PropertyItem<int>("Even", () => kept, value => kept = value - (value % (1 + 1)), new NumberPropertyEditor<int>())] };
        var box = (NumberBox)Editor(grid, "Even");

        box.Change(1 + 1 + 1);

        await Assert.That(kept).IsEqualTo(1 + 1);
        await Assert.That(box.Value).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies an object held as the type it derives from still shows every property of its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DerivedTarget_ShowsItsOwnPropertiesToo()
    {
        ReaderSettings[] books = [new(), new NovelSettings()];
        using var grid = new PropertyGrid { Target = books[0] };
        var plain = grid.Properties.Count;

        grid.Target = books[1];

        await Assert.That(grid.Properties.Count).IsEqualTo(plain + 1);
        await Assert.That(grid.Properties.Select(static property => property.Name)).Contains(nameof(NovelSettings.Chapter));
    }

    /// <summary>Verifies an app's editors come before the grid's own: for one property first, then for every property of a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AppEditors_ComeFirst()
    {
        var settings = new ReaderSettings();
        using var grid = new PropertyGrid
        {
            Target = settings,
            Editors = new PropertyEditorSet()
                .Add<double>(static slot =>
                {
                    var slider = new Slider { Minimum = slot.Property.Minimum, Maximum = slot.Property.Maximum };
                    slot.Link(value => slider.Value = value, slider.ValueChanged);
                    return slider;
                })
                .Add<string>(nameof(ReaderSettings.Title), static slot => new Label { Text = slot.Property.Value })
                .Add(nameof(ReaderSettings.Language), PropertyEditors.Password)
                .Add<TimeOnly>(new TimePropertyEditor()),
        };

        ((Slider)Editor(grid, nameof(ReaderSettings.FontSize))).Change(NewSize);

        await Assert.That(settings.FontSize).IsEqualTo(NewSize);
        await Assert.That(Editor(grid, nameof(ReaderSettings.Title))).IsTypeOf<Label>();
        await Assert.That(((TextField)Editor(grid, nameof(ReaderSettings.Language))).Kind).IsEqualTo(TextFieldKind.Password);
        await Assert.That(Editor(grid, nameof(ReaderSettings.Ruler))).IsTypeOf<Switch>();
    }

    /// <summary>Verifies a new target lets go of the one before, and no target empties the grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewTarget_LetsGoOfTheOld()
    {
        var first = new ReaderSettings();
        using var grid = new PropertyGrid { Target = first };
        var old = (TextField)Editor(grid, nameof(ReaderSettings.Title));

        grid.Target = new ReaderSettings { Title = "Second" };
        first.Title = "Changed";
        var shown = ((TextField)Editor(grid, nameof(ReaderSettings.Title))).Text;
        var kept = old.Text;
        old.Edit("Ignored", 0);
        grid.Target = null;

        await Assert.That(kept).IsEqualTo("Guide");
        await Assert.That(shown).IsEqualTo("Second");
        await Assert.That(first.Title).IsEqualTo("Changed");
        await Assert.That(grid.Properties).IsEmpty();
        await Assert.That(((IPanel)grid.Children[0]).Children).IsEmpty();
    }

    /// <summary>Verifies an object of a type nobody registered shows nothing, and registering its type shows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypeTheBuildCannotSee_IsRegisteredByHand()
    {
        object unseen = new Unseen(Page);
        using var grid = new PropertyGrid { Target = unseen };
        var before = grid.Properties.Count;

        PropertySources.Register<Unseen>(static target => [new PropertyItem<int>(nameof(Unseen.Number), () => target.Number, null, new NumberPropertyEditor<int>())]);
        grid.Target = null;
        grid.Target = unseen;

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(((NumberBox)Editor(grid, nameof(Unseen.Number))).Value).IsEqualTo(Page);
        await Assert.That(Editor(grid, nameof(Unseen.Number)).IsEnabled).IsFalse();
    }

    /// <summary>Verifies giving the grid what it has already keeps its editors, so what the user is typing stays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SameTargetAndEditors_KeepTheEditorsShown()
    {
        var settings = new ReaderSettings();
        var editors = new PropertyEditorSet();
        using var grid = new PropertyGrid { Target = settings, Editors = editors };
        var before = Editor(grid, nameof(ReaderSettings.Title));

        grid.Target = settings;
        grid.Editors = editors;
        var after = Editor(grid, nameof(ReaderSettings.Title));
        grid.Editors = null!;

        await Assert.That(after).IsSameReferenceAs(before);
        await Assert.That(grid.Editors).IsNotNull();
        await Assert.That(Editor(grid, nameof(ReaderSettings.Title))).IsNotSameReferenceAs(before);
    }

    /// <summary>Verifies a day that must be given and a time that may be missing have pickers that write them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequiredDayAndOptionalTime_HavePickers()
    {
        var day = DateOnly.MinValue;
        TimeOnly? time = null;
        using var grid = new PropertyGrid
        {
            Properties =
            [
                new PropertyItem<DateOnly>("Day", () => day, value => day = value, new DatePropertyEditor()),
                new PropertyItem<TimeOnly?>("Time", () => time, value => time = value, new TimePropertyEditor()),
            ],
        };

        ((DatePicker)Editor(grid, "Day")).Choose(DateOnly.MaxValue);
        ((TimePicker)Editor(grid, "Time")).Choose(new(Stars, 0));

        await Assert.That(day).IsEqualTo(DateOnly.MaxValue);
        await Assert.That(time).IsEqualTo(new TimeOnly(Stars, 0));
    }

    /// <summary>Verifies a value that is none of the choices shows no choice, rather than the wrong one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueThatIsNoChoice_ShowsNone()
    {
        using var grid = new PropertyGrid { Properties = [new PropertyItem<int>("Columns", static () => Page, null, PropertyEditors.Choice<int>(new("One", 1), new("Four", Stars)))] };

        await Assert.That(((ComboBox)Editor(grid, "Columns")).SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies an editor keeps the tool tip it was made with, and has the property's description otherwise.</summary>
    /// <param name="own">The editor's own tool tip.</param>
    /// <param name="shown">The tool tip shown.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "How wide it is")]
    [Arguments("Drag me", "Drag me")]
    public async Task EditorsOwnToolTip_IsKept(string own, string shown)
    {
        using var grid = new PropertyGrid
        {
            Editors = new PropertyEditorSet().Add<int>(_ => new Label { ToolTip = own }),
            Properties = [new PropertyItem<int>("Wide", static () => Page, null, new NumberPropertyEditor<int>()) { Description = "How wide it is" }],
        };

        await Assert.That(Editor(grid, "Wide").ToolTip).IsEqualTo(shown);
    }

    /// <summary>Verifies writing to a property nobody may change does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WritingAReadOnlyProperty_DoesNothing()
    {
        var item = new PropertyItem<int>("Fixed", static () => Page, null, new NumberPropertyEditor<int>());

        item.Write(Stars);

        await Assert.That(item.IsReadOnly).IsTrue();
        await Assert.That(item.Value).IsEqualTo(Page);
    }

    /// <summary>Verifies a reader names each editor by the label beside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_NamesEditorsByTheirLabels()
    {
        using var grid = new PropertyGrid { Target = new ReaderSettings() };
        using var driver = new ElementDriver(grid, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var rows = (Grid)grid.Children[0];
        var nodes = tree.Get(tree.Get(WindowContents.Content(tree).Id)!.Children[0])!;

        for (var i = 1; i < rows.Children.Count; i++)
        {
            if (rows.Children[i - 1] is Label { Kind: not LabelKind.Heading } label && rows.Children[i] is not Label)
            {
                await Assert.That(tree.Get(nodes.Children[i])!.Name).IsEqualTo(label.Text);
            }
        }
    }

    /// <summary>Draws a property grid into the gallery for review, and checks every editor starts at the same place.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsProperties(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var grid = new PropertyGrid { Target = new ReaderSettings() };
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-properties.png", grid, cancellationToken);
        var left = Editor(grid, nameof(ReaderSettings.FontSize)).Bounds.X;

        await Assert.That(Editor(grid, nameof(ReaderSettings.FontSize)).Bounds.Height).IsGreaterThan(0);
        await Assert.That(Editor(grid, nameof(ReaderSettings.Title)).Bounds.X).IsEqualTo(left);
        await Assert.That(Editor(grid, nameof(ReaderSettings.Theme)).Bounds.X).IsEqualTo(left);
    }

    /// <summary>Verifies values are written as the user's culture does, and nothing for no value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueTexts_FollowTheCulture()
    {
        await Assert.That(ValueTexts.Of(NewSize)).IsEqualTo(NewSize.ToString(CultureInfo.CurrentCulture));
        await Assert.That(ValueTexts.Of<object?>(null)).IsEqualTo(string.Empty);
        await Assert.That(ValueTexts.Of('a')).IsEqualTo("a");
        await Assert.That(ValueTexts.Of("words")).IsEqualTo("words");
    }

    /// <summary>Gets the editor of a property, beside the name shown for it.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="property">The property's name in code.</param>
    /// <returns>The editor.</returns>
    /// <exception cref="ArgumentException">The grid has no such property.</exception>
    private static IElement Editor(PropertyGrid grid, string property)
    {
        var name = grid.Properties.First(item => item.Name == property).DisplayName;
        var cells = ((Grid)grid.Children[0]).Children;
        for (var i = 0; i < cells.Count - 1; i += 1 + 1)
        {
            if (cells[i] is Label label && label.Text == name)
            {
                return cells[i + 1];
            }
        }

        throw new ArgumentException($"No row is called {name}.", nameof(property));
    }

    /// <summary>An object only ever held as an <see cref="object"/>.</summary>
    /// <param name="Number">Its number.</param>
    private sealed record Unseen(int Number);
}
