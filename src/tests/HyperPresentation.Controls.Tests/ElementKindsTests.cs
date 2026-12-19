// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the behaviour the later element kinds share: how they are published to readers, keyed, lit and clicked.</summary>
public sealed class ElementKindsTests
{
    /// <summary>The first number box's value.</summary>
    private const double Start = 5;

    /// <summary>A share.</summary>
    private const double Share = 0.4;

    /// <summary>A half.</summary>
    private const double Half = 0.5;

    /// <summary>The far end of a control, as a fraction.</summary>
    private const double NearEnd = 0.9;

    /// <summary>The most a box takes.</summary>
    private const double Most = 100;

    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The tall viewport's side.</summary>
    private const int Wide = 600;

    /// <summary>The tall viewport's height.</summary>
    private const int Tall = 1200;

    /// <summary>The year of the chosen date.</summary>
    private const int Year = 2026;

    /// <summary>Gets a maker of each element that marks itself as taking the keyboard.</summary>
    /// <returns>The makers.</returns>
    public static IEnumerable<Func<IElement>> KeyboardElements()
    {
        yield return static () => new Breadcrumb();
        yield return static () => new CalendarView();
        yield return static () => new Carousel();
        yield return static () => new Chart();
        yield return static () => new ColorPicker();
        yield return static () => new DatePicker();
        yield return static () => new Expander();
        yield return static () => new Link();
        yield return static () => new MenuButton();
        yield return static () => new NumberBox();
        yield return static () => new RangeSlider();
        yield return static () => new SegmentedControl();
        yield return static () => new ShortcutField();
        yield return static () => new SplitView { Divider = new(0, 0, 1, 1) };
        yield return static () => new Switch();
        yield return static () => new Table();
        yield return static () => new TileView();
        yield return static () => new TimePicker();
        yield return static () => new ToolButton();
        yield return static () => new TreeView();
    }

    /// <summary>Verifies the divider between two panes takes the keyboard, and is passed over while only one pane is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Divider_TakesTheKeyboardOnlyBetweenTwoPanes()
    {
        const int side = 200;
        var second = new Column();
        var split = new SplitView();
        split.Add(new Column());
        split.Add(second);
        using var frame = new CpuFrame(side, side);
        using var host = HostInput.Laid(frame, split, side, side);
        var between = ElementKinds.TakesKeyboard(split);

        second.IsVisible = false;
        HostInput.Paint(frame, host);

        await Assert.That(between).IsTrue();
        await Assert.That(ElementKinds.TakesKeyboard(split)).IsFalse();
    }

    /// <summary>Verifies the role a reader takes each kind to have.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Role_NamesEveryKind()
    {
        await Assert.That(ElementKinds.Role(new Switch())).IsEqualTo(AccessibleRole.ToggleButton);
        await Assert.That(ElementKinds.Role(new ToolButton { IsToggle = true })).IsEqualTo(AccessibleRole.ToggleButton);
        await Assert.That(ElementKinds.Role(new ToolButton())).IsEqualTo(AccessibleRole.Button);
        await Assert.That(ElementKinds.Role(new Link())).IsEqualTo(AccessibleRole.Link);
        await Assert.That(ElementKinds.Role(new NumberBox())).IsEqualTo(AccessibleRole.SpinButton);
        await Assert.That(ElementKinds.Role(new TimePicker())).IsEqualTo(AccessibleRole.SpinButton);
        await Assert.That(ElementKinds.Role(new SegmentedControl())).IsEqualTo(AccessibleRole.TabList);
        await Assert.That(ElementKinds.Role(new Breadcrumb())).IsEqualTo(AccessibleRole.Landmark);
        await Assert.That(ElementKinds.Role(new MenuButton())).IsEqualTo(AccessibleRole.Button);
        await Assert.That(ElementKinds.Role(new ToolBar())).IsEqualTo(AccessibleRole.ToolBar);
        await Assert.That(ElementKinds.Role(new StatusBar())).IsEqualTo(AccessibleRole.StatusBar);
        await Assert.That(ElementKinds.Role(new InfoBar())).IsEqualTo(AccessibleRole.StatusBar);
        await Assert.That(ElementKinds.Role(new BusyIndicator())).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(ElementKinds.Role(new Spacer())).IsEqualTo(AccessibleRole.Panel);
        await Assert.That(ElementKinds.Role(new Grid())).IsEqualTo(AccessibleRole.Panel);
        await Assert.That(ElementKinds.Role(new Expander())).IsEqualTo(AccessibleRole.Group);
        await Assert.That(ElementKinds.Role(new RadioGroup())).IsEqualTo(AccessibleRole.Group);
        await Assert.That(ElementKinds.Role(new TreeView())).IsEqualTo(AccessibleRole.Tree);
        await Assert.That(ElementKinds.Role(new Table())).IsEqualTo(AccessibleRole.Table);
        await Assert.That(ElementKinds.Role(new DatePicker())).IsEqualTo(AccessibleRole.ComboBox);
        await Assert.That(ElementKinds.Role(new CalendarView())).IsEqualTo(AccessibleRole.Calendar);
        await Assert.That(ElementKinds.Role(new ColorPicker())).IsEqualTo(AccessibleRole.List);
        await Assert.That(ElementKinds.Role(new TileView())).IsEqualTo(AccessibleRole.List);
        await Assert.That(ElementKinds.Role(new ImageView())).IsEqualTo(AccessibleRole.Image);
        await Assert.That(ElementKinds.Role(new SplitView())).IsEqualTo(AccessibleRole.SplitPane);
        await Assert.That(ElementKinds.Role(new Canvas { Role = AccessibleRole.Document })).IsEqualTo(AccessibleRole.Document);
        await Assert.That(ElementKinds.Role(new SheetView())).IsEqualTo(AccessibleRole.Document);
        await Assert.That(ElementKinds.Role(new Meter())).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(ElementKinds.Role(new Button())).IsNull();
    }

    /// <summary>Verifies the name a reader speaks for each kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameOf_SpeaksTheKindsLabel()
    {
        var picker = new DatePicker { Placeholder = "Pick a day" };
        var named = new DatePicker();
        named.Choose(new(Year, 1, 1));
        var tiles = new TileView { Tiles = [new("First", null), new("Second", null)], SelectedIndex = 1 };
        var table = new Table { Columns = ["A", "B"], Rows = [["x", "y"], ["p", "q"]], SelectedIndex = 1 };
        var tree = new TreeView { Roots = [new("Root")] };
        var picked = new ColorPicker { Colors = [0xFF112233U], ColorNames = ["Calm"] };

        await Assert.That(ElementKinds.NameOf(new Switch { Text = "Sound" })).IsEqualTo("Sound");
        await Assert.That(ElementKinds.NameOf(new Link { Text = "More" })).IsEqualTo("More");
        await Assert.That(ElementKinds.NameOf(new Breadcrumb { Items = ["A", "B"] })).IsEqualTo("A › B");
        await Assert.That(ElementKinds.NameOf(new InfoBar { Title = "Saved", Message = "Done" })).IsEqualTo("Saved: Done");
        await Assert.That(ElementKinds.NameOf(new InfoBar { Message = "Done" })).IsEqualTo("Done");
        await Assert.That(ElementKinds.NameOf(new BusyIndicator { Text = "Loading" })).IsEqualTo("Loading");
        await Assert.That(ElementKinds.NameOf(new SegmentedControl { Items = ["Day", "Week"], SelectedIndex = 1 })).IsEqualTo("Week");
        await Assert.That(ElementKinds.NameOf(new SegmentedControl { Name = "Range" })).IsNull();
        await Assert.That(ElementKinds.NameOf(new ToolButton { Text = "Bold" })).IsEqualTo("Bold");
        await Assert.That(ElementKinds.NameOf(new ToolButton { ToolTip = "Italic" })).IsEqualTo("Italic");
        await Assert.That(ElementKinds.NameOf(new Expander { Header = "More" })).IsEqualTo("More");
        await Assert.That(ElementKinds.NameOf(new MenuButton { Text = "File" })).IsEqualTo("File");
        await Assert.That(ElementKinds.NameOf(new MenuButton { ToolTip = "Open" })).IsEqualTo("Open");
        await Assert.That(ElementKinds.NameOf(tree)).IsNull();
        tree.SelectedNode = tree.Roots[0];
        await Assert.That(ElementKinds.NameOf(tree)).IsEqualTo("Root");
        await Assert.That(ElementKinds.NameOf(tiles)).IsEqualTo("Second");
        await Assert.That(ElementKinds.NameOf(table)).IsEqualTo("A p, B q");
        await Assert.That(ElementKinds.NameOf(picker)).IsEqualTo("Pick a day");
        await Assert.That(ElementKinds.NameOf(named)).IsEqualTo(named.Shown);
        await Assert.That(ElementKinds.NameOf(new CalendarView())).IsNotNull();
        await Assert.That(ElementKinds.NameOf(picked)).IsEqualTo(ElementColors.NameOf(picked));
        await Assert.That(ElementKinds.NameOf(new ImageView { Description = "Logo" })).IsEqualTo("Logo");
        await Assert.That(ElementKinds.NameOf(new Canvas { Label = "Chart" })).IsEqualTo("Chart");
        await Assert.That(ElementKinds.NameOf(new SheetView { Label = "Pages" })).IsEqualTo("Pages");
        await Assert.That(ElementKinds.NameOf(new Badge { Text = "3" })).IsEqualTo("3");
        await Assert.That(ElementKinds.NameOf(new Button())).IsNull();
    }

    /// <summary>Verifies the value a reader follows for each kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueOf_FollowsTheKindsState()
    {
        var split = new SplitView { Position = Share };
        var table = new Table { Columns = ["A"], Rows = [["x"]], SelectedIndex = 0 };
        var color = new ColorPicker { Colors = [0xFF112233U], ColorNames = ["Calm"] };
        var time = new TimePicker();
        var date = new DatePicker();

        var on = await Assert.That(ElementKinds.ValueOf(new Switch { IsOn = true })).IsTypeOf<bool>();
        await Assert.That(on).IsTrue();
        await Assert.That(ElementKinds.ValueOf(new NumberBox { Value = Start })).IsEqualTo(Start);
        await Assert.That(ElementKinds.ValueOf(new SegmentedControl { Items = ["a", "b"], SelectedIndex = 1 })).IsEqualTo(1);
        await Assert.That(ElementKinds.ValueOf(split)).IsEqualTo(Share);
        await Assert.That(ElementKinds.ValueOf(table)).IsEqualTo(0);
        await Assert.That(ElementKinds.ValueOf(date)).IsEqualTo(date.Shown);
        await Assert.That(ElementKinds.ValueOf(time)).IsEqualTo(time.Shown);
        await Assert.That(ElementKinds.ValueOf(new CalendarView())).IsTypeOf<string>();
        await Assert.That(ElementKinds.ValueOf(color)).IsEqualTo(ElementColors.Hex(color.SelectedColor));
        await Assert.That(ElementKinds.ValueOf(new SheetView())).IsEqualTo(1);
        await Assert.That(ElementKinds.ValueOf(new Meter { Value = Half })).IsEqualTo(Half);
        await Assert.That(ElementKinds.ValueOf(new Button())).IsNull();
    }

    /// <summary>Verifies the states and actions a reader is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StatesAndActions_DescribeWhatTheKindCanDo()
    {
        await Assert.That(ElementKinds.States(new Switch { IsOn = true })).IsEqualTo(AccessibleStates.Checked | AccessibleStates.Pressed);
        await Assert.That(ElementKinds.States(new ToolButton { IsToggle = true, IsChecked = true })).IsEqualTo(AccessibleStates.Checked | AccessibleStates.Pressed);
        await Assert.That(ElementKinds.States(new NumberBox())).IsEqualTo(AccessibleStates.Editable);
        await Assert.That(ElementKinds.States(new BusyIndicator { IsActive = true })).IsEqualTo(AccessibleStates.Busy);
        await Assert.That(ElementKinds.States(new Expander { IsExpanded = true })).IsEqualTo(AccessibleStates.Expandable | AccessibleStates.Expanded);
        await Assert.That(ElementKinds.States(new Expander())).IsEqualTo(AccessibleStates.Expandable);
        await Assert.That(ElementKinds.States(new MenuButton())).IsEqualTo(AccessibleStates.Expandable);
        await Assert.That(ElementKinds.States(new SplitView { IsStacked = true })).IsEqualTo(AccessibleStates.Vertical);
        await Assert.That(ElementKinds.States(new SplitView())).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(ElementKinds.States(new Button())).IsEqualTo(AccessibleStates.None);

        await Assert.That(ElementKinds.Actions(new Switch())).IsEqualTo(ActionSets.Toggle);
        await Assert.That(ElementKinds.Actions(new Link())).IsEqualTo(ActionSets.Click);
        await Assert.That(ElementKinds.Actions(new ToolButton())).IsEqualTo(ActionSets.Click);
        await Assert.That(ElementKinds.Actions(new Expander { IsExpanded = true })).IsEqualTo(ActionSets.Collapse);
        await Assert.That(ElementKinds.Actions(new Expander())).IsEqualTo(ActionSets.Expand);
        await Assert.That(ElementKinds.Actions(new Button())).IsNull();
    }

    /// <summary>Verifies that a reader's action does what the user would.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Act_DoesTheKindsAction()
    {
        var toggle = new Switch();
        var link = new Link();
        var tool = new ToolButton();
        var expander = new Expander();
        var clicks = 0;
        using var watch = link.Clicked.SubscribeSafe(_ => clicks++);
        using var toolWatch = tool.Clicked.SubscribeSafe(_ => clicks++);

        await Assert.That(ElementKinds.Act(toggle)).IsTrue();
        await Assert.That(ElementKinds.Act(link)).IsTrue();
        await Assert.That(ElementKinds.Act(tool)).IsTrue();
        await Assert.That(ElementKinds.Act(expander)).IsTrue();
        await Assert.That(ElementKinds.Act(new Button())).IsFalse();

        await Assert.That(toggle.IsOn).IsTrue();
        await Assert.That(clicks).IsEqualTo(1 + 1);
        await Assert.That(expander.IsExpanded).IsTrue();
    }

    /// <summary>Verifies that the keys of a switch, link, tool button and segmented control do what the user expects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_DrivesSimpleKinds()
    {
        var toggle = new Switch();
        var link = new Link();
        var tool = new ToolButton();
        var segments = new SegmentedControl { Items = ["a", "b", "c"], SelectedIndex = 1 };
        var column = new Column();
        column.Add(toggle);
        column.Add(link);
        column.Add(tool);
        column.Add(segments);
        using var driver = new ElementDriver(column);
        var clicks = 0;
        using var linkWatch = link.Clicked.SubscribeSafe(_ => clicks++);
        using var toolWatch = tool.Clicked.SubscribeSafe(_ => clicks++);

        driver.Host.Focus(toggle);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Space);
        driver.Host.Focus(link);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Enter);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Space);
        driver.Host.Focus(tool);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Enter);
        driver.Host.Focus(segments);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Left);
        var afterLeft = segments.SelectedIndex;
        _ = driver.Key(HyperPresentation.Core.Input.Key.End);
        var afterEnd = segments.SelectedIndex;
        _ = driver.Key(HyperPresentation.Core.Input.Key.Right);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Home);
        var afterHome = segments.SelectedIndex;
        var unused = driver.Key(HyperPresentation.Core.Input.Key.A);

        await Assert.That(toggle.IsOn).IsTrue();
        await Assert.That(clicks).IsEqualTo(1 + 1 + 1);
        await Assert.That(afterLeft).IsEqualTo(0);
        await Assert.That(afterEnd).IsEqualTo(1 + 1);
        await Assert.That(afterHome).IsEqualTo(0);
        await Assert.That(unused).IsFalse();
        await Assert.That(ElementKinds.Key(driver.Host, new Button(), HyperPresentation.Core.Input.Key.Space, KeyModifiers.None)).IsFalse();
        await Assert.That(ElementKinds.Key(driver.Host, segments, HyperPresentation.Core.Input.Key.A, KeyModifiers.None)).IsFalse();
        foreach (var key in Enum.GetValues<Key>())
        {
            _ = ElementKinds.Key(driver.Host, segments, key, KeyModifiers.None);
        }
    }

    /// <summary>Verifies that a tree, tiles and a table name their selection, or fall back when nothing is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameOf_ReadsTheSelectionOrFallsBack()
    {
        var leaf = new TreeNode("Leaf", []);
        var tree = new TreeView { Name = "Contents", Roots = [leaf] };
        var unchosen = ElementKinds.NameOf(tree);
        tree.SelectedNode = leaf;
        var tiles = new TileView { Tiles = [new Tile("Cover", null)] };
        var noTile = ElementKinds.NameOf(tiles);
        tiles.SelectedIndex = 0;
        var table = new Table { Rows = [["Guide", "12"]] };
        var noRow = ElementKinds.NameOf(table);
        table.SelectedIndex = 0;

        await Assert.That(unchosen).IsNull();
        await Assert.That(ElementKinds.NameOf(tree)).IsEqualTo("Leaf");
        await Assert.That(noTile).IsNull();
        await Assert.That(ElementKinds.NameOf(tiles)).IsEqualTo("Cover");
        await Assert.That(noRow).IsNull();
        await Assert.That(ElementKinds.NameOf(table)).IsEqualTo("Guide, 12");
    }

    /// <summary>Verifies that a number box steps with the arrow and page keys, tidies on Enter and edits as text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumberBox_KeysStepAndEdit()
    {
        var number = new NumberBox { Value = Start, Minimum = 0, Maximum = Most, Step = 0 };
        var column = new Column();
        column.Add(number);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(number);

        _ = driver.Key(HyperPresentation.Core.Input.Key.Up);
        var up = number.Value;
        _ = driver.Key(HyperPresentation.Core.Input.Key.Down);
        _ = driver.Key(HyperPresentation.Core.Input.Key.PageUp);
        var page = number.Value;
        _ = driver.Key(HyperPresentation.Core.Input.Key.PageDown);
        _ = driver.Key(HyperPresentation.Core.Input.Key.Enter);
        var back = number.Value;
        _ = driver.Key(HyperPresentation.Core.Input.Key.Home);
        var handled = driver.Key(HyperPresentation.Core.Input.Key.A);
        driver.Type("1");
        driver.Type("x");

        await Assert.That(up).IsEqualTo(Start + 1);
        await Assert.That(page).IsEqualTo(Start + number.PageStep);
        await Assert.That(back).IsEqualTo(Start);
        await Assert.That(handled).IsFalse();
        var letter = new Rune('x');
        await Assert.That(ElementKinds.Type(number, letter)).IsFalse();
        await Assert.That(ElementKinds.Type(new Button(), letter)).IsFalse();
    }

    /// <summary>Verifies that clicking a number box's stepper steps it, and clicking a segment chooses it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_StepsNumbersAndChoosesSegments()
    {
        var number = new NumberBox { Value = Start, Minimum = 0, Maximum = Most };
        var segments = new SegmentedControl { Items = ["a", "b", "c"] };
        var column = new Column();
        column.Add(number);
        column.Add(segments);
        using var driver = new ElementDriver(column);

        driver.ClickAt(number.Bounds.Right - Near, number.Bounds.Y + Near);
        var stepped = number.Value;
        driver.ClickAcross(segments, NearEnd);

        await Assert.That(stepped).IsNotEqualTo(Start);
        await Assert.That(segments.SelectedIndex).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that hovering and leaving light and put out the part of a kind under the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HoverAndLeave_LightTheParts()
    {
        var segments = new SegmentedControl { Items = ["a", "b", "c"] };
        var crumbs = new Breadcrumb { Items = ["Home", "Docs", "Page"] };
        var colors = new ColorPicker();
        var calendar = new CalendarView();
        var column = new Column();
        column.Add(segments);
        column.Add(crumbs);
        column.Add(colors);
        column.Add(calendar);
        using var driver = new ElementDriver(column);

        var first = driver.Move(segments.Bounds.X + Near, DriverY(segments));
        var same = driver.Move(segments.Bounds.X + Near + 1, DriverY(segments));
        var segment = segments.HoverSegment;
        _ = driver.Move(crumbs.Bounds.X + Near, DriverY(crumbs));
        var crumb = crumbs.HoverCrumb;
        _ = driver.Move(colors.Bounds.X + Near, colors.Bounds.Y + Near);
        var swatch = colors.HoverSwatch;
        _ = driver.Move(calendar.Bounds.X + Near, calendar.Bounds.Bottom - Near);
        var cell = calendar.HoverCell;

        ElementKinds.Leave(segments);
        ElementKinds.Leave(crumbs);
        ElementKinds.Leave(colors);
        ElementKinds.Leave(calendar);
        ElementKinds.Leave(new Button());

        await Assert.That(first).IsTrue();
        await Assert.That(same).IsFalse();
        await Assert.That(segment).IsEqualTo(0);
        await Assert.That(crumb).IsEqualTo(0);
        await Assert.That(swatch).IsGreaterThanOrEqualTo(-1);
        await Assert.That(cell).IsGreaterThanOrEqualTo(-1);
        await Assert.That(segments.HoverSegment).IsEqualTo(-1);
        await Assert.That(crumbs.HoverCrumb).IsEqualTo(-1);
        await Assert.That(colors.HoverSwatch).IsEqualTo(-1);
        await Assert.That(calendar.HoverCell).IsEqualTo(-1);
    }

    /// <summary>Verifies that an element that takes the keyboard is told so and a plain label is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TakesKeyboard_ListsTheKinds()
    {
        await Assert.That(ElementKinds.TakesKeyboard(new Switch())).IsTrue();
        await Assert.That(ElementKinds.TakesKeyboard(new SheetView())).IsTrue();
        await Assert.That(ElementKinds.TakesKeyboard(new Canvas { IsFocusable = true })).IsTrue();
        await Assert.That(ElementKinds.TakesKeyboard(new Canvas { IsFocusable = false })).IsFalse();
        await Assert.That(ElementKinds.TakesKeyboard(new Label())).IsFalse();
        await Assert.That(ElementKinds.Stretches(new InfoBar())).IsTrue();
        await Assert.That(ElementKinds.Stretches(new Label())).IsFalse();
    }

    /// <summary>Verifies that every element that marks itself as taking the keyboard is told so, whatever it is.</summary>
    /// <param name="element">The element, made fresh for the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(KeyboardElements))]
    public async Task TakesKeyboard_ElementsThatMarkThemselves_AreTold(IElement element)
    {
        await Assert.That(element).IsAssignableTo<IKeyboardElement>();
        await Assert.That(ElementKinds.TakesKeyboard(element)).IsTrue();
    }

    /// <summary>Verifies that an element that does not mark itself takes the keyboard only for another reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TakesKeyboard_AnElementThatIsNotMarked_IsNotTold()
    {
        IElement[] plain = [new Label(), new Column(), new Separator(), new Canvas { IsFocusable = false }];

        foreach (var element in plain)
        {
            await Assert.That(ElementKinds.TakesKeyboard(element)).IsFalse();
        }
    }

    /// <summary>Verifies that every kind is measured and drawn without trouble.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsEveryKind()
    {
        var column = new Column();
        column.Add(new Switch { Text = "On", IsOn = true });
        column.Add(new Link { Text = "Link" });
        column.Add(new Breadcrumb { Items = ["A", "B"] });
        column.Add(new InfoBar { Title = "T", Message = "M" });
        column.Add(new BusyIndicator { IsActive = true });
        column.Add(new NumberBox { Value = Start });
        column.Add(new SegmentedControl { Items = ["a", "b"] });
        column.Add(new ToolButton { Text = "Tool", IsToggle = true, IsChecked = true });
        column.Add(new CalendarView());
        column.Add(new DatePicker());
        column.Add(new TimePicker());
        column.Add(new ColorPicker());
        column.Add(new ImageView());
        column.Add(new Canvas());
        column.Add(new Spacer());
        using var driver = new ElementDriver(column, Wide, Tall);

        driver.Paint();

        await Assert.That(driver.Host.IsAnimating).IsTrue();
        await Assert.That(ElementKinds.Measure(driver.Host.Look, new Spacer())).IsNotNull();
        await Assert.That(ElementKinds.Measure(driver.Host.Look, new Button())).IsNull();
        await Assert.That(ElementKinds.MeasureInputs(driver.Host.Look, new Button())).IsNull();
    }

    /// <summary>Verifies that a stopped busy indicator draws nothing and does not ask for animation frames.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_AStoppedBusyIndicator_DoesNotAnimate()
    {
        using var column = new Column();
        column.Add(new BusyIndicator { IsActive = false });
        using var driver = new ElementDriver(column, Wide, Tall);

        driver.Paint();

        await Assert.That(driver.Host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies that a canvas inside a media player that is not the player's picture is measured as any canvas is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureInputs_ACanvasInAMediaPlayerThatIsNotItsPicture_IsMeasuredAsACanvas()
    {
        using var column = new Column();
        using var player = new MediaPlayer();
        var extra = new Canvas();
        player.Add(extra);
        column.Add(player);
        using var driver = new ElementDriver(column, Wide, Tall);

        var measured = ElementKinds.MeasureInputs(driver.Host.Look, extra);

        await Assert.That(measured).IsEqualTo(ElementCanvases.Measure(driver.Host.Look));
    }

    /// <summary>Gets the row of the middle of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The row.</returns>
    private static double DriverY(IElement element) => ElementDriver.MiddleY(element);
}
