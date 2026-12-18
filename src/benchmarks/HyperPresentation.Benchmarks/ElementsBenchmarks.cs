// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the panels, data views, date and picture elements on the CPU backend: steady frames of each, a multi-line field whose
/// lines are already wrapped, and the keyboard walking a large tree. Each frame is drawn twice in setup so every shape is cached.
/// </summary>
public class ElementsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The chapters at the top of the large tree.</summary>
    private const int Chapters = 1_000;

    /// <summary>The sections under each chapter.</summary>
    private const int Sections = 10;

    /// <summary>The rows of the large table.</summary>
    private const int Rows = 100_000;

    /// <summary>The paragraphs in the multi-line field.</summary>
    private const int Paragraphs = 40;

    /// <summary>The sides of the picture, in pixels.</summary>
    private const int PictureSide = 256;

    /// <summary>The year the dates are in.</summary>
    private const int Year = 2026;

    /// <summary>The month the dates are in.</summary>
    private const int Month = 3;

    /// <summary>The progress ring's progress.</summary>
    private const double Ring = 0.4;

    /// <summary>The meter's level.</summary>
    private const double Level = 0.8;

    /// <summary>The meter's warning mark.</summary>
    private const double WarningLevel = 0.7;

    /// <summary>The meter's critical mark.</summary>
    private const double CriticalLevel = 0.9;

    /// <summary>What the toast with an action says.</summary>
    private const string ToastText = "Deleted 3 files";

    /// <summary>The label of the toast's action.</summary>
    private const string ToastAction = "Undo";

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The host of the cards, icons, titles and accordion.</summary>
    private ElementHost _display = null!;

    /// <summary>The host of the feedback parts, with a toast shown and a popover open.</summary>
    private ElementHost _feedback = null!;

    /// <summary>The host with a toast that has an action, held up by the pointer.</summary>
    private ElementHost _actionToast = null!;

    /// <summary>The x of a point on the toast's words.</summary>
    private int _toastTextX;

    /// <summary>The y of a point on the toast's words.</summary>
    private int _toastTextY;

    /// <summary>The x of a point on the toast's action.</summary>
    private int _toastActionX;

    /// <summary>The y of a point on the toast's action.</summary>
    private int _toastActionY;

    /// <summary>The host of the closable tabs and the breadcrumb trail.</summary>
    private ElementHost _navigation = null!;

    /// <summary>The host of the split view, expanders and form grid.</summary>
    private ElementHost _panels = null!;

    /// <summary>The host of the large tree beside the large table.</summary>
    private ElementHost _data = null!;

    /// <summary>The host of the calendar and the date picker with its calendar open.</summary>
    private ElementHost _dates = null!;

    /// <summary>The host of the colour picker and the picture.</summary>
    private ElementHost _pictures = null!;

    /// <summary>The host of the long multi-line field.</summary>
    private ElementHost _notes = null!;

    /// <summary>The large tree.</summary>
    private TreeView _tree = null!;

    /// <summary>Creates the backend and the windows, and draws each twice so its shapes and lines are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _panels = Host(Panels());
        _tree = LargeTree();
        _data = Host(Data(_tree));
        _dates = Host(Dates());
        _pictures = Host(Pictures());
        _notes = Host(Notes());
        _navigation = Host(Navigation());
        _feedback = Host(Feedback());
        _display = Host(Display());
        _actionToast = Host(Feedback());
        _ = _actionToast.ShowToast(ToastText, Controls.Elements.InfoKind.Information, ToastAction);
        var box = ToastPainter.Bounds(_look, _actionToast.Viewport, ToastText, ToastAction);
        var action = ToastPainter.ActionBounds(_look, in box, ToastAction);
        _toastTextX = (int)box.X + 1;
        _toastTextY = (int)(box.Y + (box.Height / (1 + 1)));
        _toastActionX = (int)(action.X + (action.Width / (1 + 1)));
        _toastActionY = (int)(action.Y + (action.Height / (1 + 1)));
        Paint(_actionToast);
        _ = Move(_toastTextX, _toastTextY);
        _feedback.ShowToast("Saved to Documents", Controls.Elements.InfoKind.Success, TimeSpan.FromDays(1));
        var zoom = new Popover();
        zoom.Add(new Slider { Value = Sections });
        _feedback.ShowPopover(zoom, ((Column)_feedback.Content).Children[0]);
        _ = ElementLayout.Update(_dates);
        var picker = ((Row)_dates.Content).Children[1].Bounds;
        var x = (int)(picker.X + (picker.Width / (1 + 1)));
        var y = (int)(picker.Y + (picker.Height / (1 + 1)));
        _ = ElementInput.Handle(_dates, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(_dates, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        _data.Focus(_tree);
        for (var i = 0; i < 1 + 1; i++)
        {
            PanelsFrame();
            DataFrame();
            DatesFrame();
            PicturesFrame();
            NotesFrame();
            NavigationFrame();
            FeedbackFrame();
            DisplayFrame();
            ToastActionFrame();
            _ = ToastActionPointer();
            _ = TreeDownAndUp();
        }
    }

    /// <summary>Releases the windows, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var host in (ElementHost[])[_panels, _data, _dates, _pictures, _notes, _navigation, _feedback, _display, _actionToast])
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws a split view of a list beside expanders that hold a form grid and a multi-line field.</summary>
    [Benchmark]
    public void PanelsFrame() => Paint(_panels);

    /// <summary>Draws a tree of eleven thousand items, every chapter open, beside a table of a hundred thousand rows; only the rows in view are drawn.</summary>
    [Benchmark]
    public void DataFrame() => Paint(_data);

    /// <summary>Draws a calendar beside a date picker with its calendar open.</summary>
    [Benchmark]
    public void DatesFrame() => Paint(_dates);

    /// <summary>Draws a colour picker beside a picture whose pixels are already with the backend.</summary>
    [Benchmark]
    public void PicturesFrame() => Paint(_pictures);

    /// <summary>Draws a multi-line field of forty paragraphs whose lines are already wrapped.</summary>
    [Benchmark]
    public void NotesFrame() => Paint(_notes);

    /// <summary>Draws a breadcrumb trail over a strip of closable tabs.</summary>
    [Benchmark]
    public void NavigationFrame() => Paint(_navigation);

    /// <summary>Draws a ring, a meter, badges, unknown progress and an empty view, under a popover and over a toast.</summary>
    [Benchmark]
    public void FeedbackFrame() => Paint(_feedback);

    /// <summary>Draws a toast with an action, held up by the pointer, over the feedback window.</summary>
    [Benchmark]
    public void ToastActionFrame() => Paint(_actionToast);

    /// <summary>Moves the pointer onto the toast's action and then onto its words.</summary>
    /// <returns>Whether the toast used both moves.</returns>
    [Benchmark]
    public bool ToastActionPointer()
    {
        var onAction = Move(_toastActionX, _toastActionY);
        var onText = Move(_toastTextX, _toastTextY);
        return onAction && onText;
    }

    /// <summary>Draws a title over cards with icons beside an accordion of settings.</summary>
    [Benchmark]
    public void DisplayFrame() => Paint(_display);

    /// <summary>Moves the keyboard down the large tree and back.</summary>
    /// <returns>Whether the tree used both keys.</returns>
    [Benchmark]
    public bool TreeDownAndUp()
    {
        var down = ElementInput.Handle(_data, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
        var up = ElementInput.Handle(_data, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Up, 0));
        return down && up;
    }

    /// <summary>Builds the display window.</summary>
    /// <returns>The window's tree.</returns>
    private static Column Display()
    {
        var cards = new Row();
        foreach (var name in (string[])["Handbook", "Journal", "Letters"])
        {
            var card = new Card();
            card.Add(new Icon { Glyph = GlyphKind.Check, IsLarge = true });
            card.Add(new Label { Text = name, Kind = LabelKind.Heading });
            card.Add(new Label { Text = "Opened today", Kind = LabelKind.Hint });
            cards.Add(card);
        }

        var accordion = new Accordion();
        var first = true;
        foreach (var header in (string[])["Pages", "Sounds", "Colours"])
        {
            var section = new Expander { Header = header, IsExpanded = first };
            first = false;
            section.Add(new Switch { Text = "Calm motion", IsOn = true });
            accordion.Add(section);
        }

        var column = new Column();
        column.Add(new Label { Text = "Recent", Kind = LabelKind.Title });
        column.Add(cards);
        column.Add(accordion);
        return column;
    }

    /// <summary>Builds the feedback window.</summary>
    /// <returns>The window's tree.</returns>
    private static Column Feedback()
    {
        var badges = new Row();
        badges.Add(new Badge { Text = "3" });
        badges.Add(new Badge { Text = "New", Kind = Controls.Elements.InfoKind.Success });
        badges.Add(new ProgressRing { Value = Ring });
        var column = new Column();
        column.Add(new Button { Text = "Zoom" });
        column.Add(badges);
        column.Add(new Meter { Value = Level, Warning = WarningLevel, Critical = CriticalLevel });
        column.Add(new ProgressBar { IsIndeterminate = true });
        column.Add(new EmptyState { Glyph = GlyphKind.Plus, Title = "No documents open", Message = "Drop a file here to read it", Grow = 1 });
        return column;
    }

    /// <summary>Builds the navigation window: a breadcrumb trail over closable tabs.</summary>
    /// <returns>The window's tree.</returns>
    private static Column Navigation()
    {
        var tabs = new TabView { Grow = 1 };
        foreach (var header in (string[])["Guide", "Notes", "Comfort settings", "Shortcuts"])
        {
            var page = new TabPage { Header = header, IsClosable = true };
            page.Add(new Label { Text = header });
            tabs.Add(page);
        }

        var column = new Column();
        column.Add(new Breadcrumb { Items = ["Library", "Guides", "Reading", "Calm pages"] });
        column.Add(tabs);
        return column;
    }

    /// <summary>Builds the panels window.</summary>
    /// <returns>The window's tree.</returns>
    private static Row Panels()
    {
        var form = new Grid();
        form.Add(new Label { Text = "Name" });
        form.Add(new TextField { Text = "Comfort" });
        form.Add(new Label { Text = "Text size" });
        form.Add(new NumberBox { Value = Sections });
        form.Add(new Label { Text = "Calm colours" });
        form.Add(new Switch { IsOn = true });
        form.Add(new Label { Text = "Notes" });
        form.Add(new TextField { Kind = TextFieldKind.MultiLine, Text = "Softer contrast and wider line spacing make long reading easier." });
        var page = new Expander { Header = "Page", IsExpanded = true };
        page.Add(form);
        var details = new Column();
        details.Add(page);
        details.Add(new Expander { Header = "Advanced" });
        var split = new SplitView { Grow = 1 };
        split.Add(new ListView { Items = ["Reading", "Comfort", "Sounds", "Shortcuts"], SelectedIndex = 1 });
        split.Add(details);
        var row = new Row();
        row.Add(split);
        return row;
    }

    /// <summary>Builds a tree of a thousand chapters of ten sections, every chapter open.</summary>
    /// <returns>The tree.</returns>
    private static TreeView LargeTree()
    {
        var roots = new TreeNode[Chapters];
        for (var i = 0; i < Chapters; i++)
        {
            var sections = new TreeNode[Sections];
            for (var j = 0; j < Sections; j++)
            {
                sections[j] = new($"Section {j}");
            }

            roots[i] = new($"Chapter {i}", sections);
        }

        var tree = new TreeView { Roots = roots, VisibleRows = Sections + Sections, SelectedNode = roots[Chapters >> 1] };
        foreach (var root in roots)
        {
            tree.Expand(root, true);
        }

        return tree;
    }

    /// <summary>Builds the data window: the tree beside a table of a hundred thousand rows.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The window's tree.</returns>
    private static Row Data(TreeView tree)
    {
        var rows = new IReadOnlyList<string>[Rows];
        for (var i = 0; i < Rows; i++)
        {
            rows[i] = [$"Document {i}", (i % Chapters).ToString(CultureInfo.InvariantCulture), "Today"];
        }

        var split = new SplitView { Grow = 1 };
        split.Add(tree);
        split.Add(new Table { Columns = ["Name", "Pages", "Changed"], Rows = rows, SelectedIndex = Rows >> 1, SortColumn = 0 });
        var row = new Row();
        row.Add(split);
        return row;
    }

    /// <summary>Builds the dates window.</summary>
    /// <returns>The window's tree.</returns>
    private static Row Dates()
    {
        var day = new DateOnly(Year, Month, Sections + Sections);
        var row = new Row();
        row.Add(new CalendarView(CultureInfo.InvariantCulture) { SelectedDate = day, Month = day });
        row.Add(new DatePicker(CultureInfo.InvariantCulture) { Date = day });
        return row;
    }

    /// <summary>Builds the pictures window.</summary>
    /// <returns>The window's tree.</returns>
    private static Row Pictures()
    {
        var pixels = new byte[PictureSide * PictureSide * sizeof(uint)];
        pixels.AsSpan().Fill(byte.MaxValue);
        var row = new Row();
        row.Add(new ColorPicker { SelectedColor = ColorPicker.CalmColors[1] });
        row.Add(new ImageView { Image = new(PictureSide, PictureSide, pixels), Description = "A white square" });
        return row;
    }

    /// <summary>Builds a window of one long multi-line field.</summary>
    /// <returns>The window's tree.</returns>
    private static Column Notes()
    {
        var text = string.Join('\n', Enumerable.Repeat("Calm, clear controls help people read for longer, so long paragraphs wrap to the field and scroll.", Paragraphs));
        var column = new Column();
        column.Add(new TextField { Kind = TextFieldKind.MultiLine, Text = text, Rows = Sections + Sections, Grow = 1 });
        return column;
    }

    /// <summary>Attaches a window's tree to a host the size of the frame.</summary>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private ElementHost Host(IElement content)
    {
        var host = ElementHost.Attach(content, _look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        return host;
    }

    /// <summary>Moves the pointer in the toast's window.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the toast used the move.</returns>
    private bool Move(int x, int y) => ElementInput.Handle(_actionToast, new(WindowEventKind.PointerMoved, x, y, 0, 0));

    /// <summary>Draws a host's frame.</summary>
    /// <param name="host">The host.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, host);
    }
}
