// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests;

/// <summary>Builds a window of every element and draws it with real text, so the whole set can be looked at in one picture.</summary>
internal static class ElementsGallery
{
    /// <summary>The number box's starting value.</summary>
    private const double FontSize = 12;

    /// <summary>The number box's smallest value.</summary>
    private const double SmallestSize = 8;

    /// <summary>The number box's largest value.</summary>
    private const double LargestSize = 28;

    /// <summary>The name of the comfort section.</summary>
    private const string Comfort = "Comfort";

    /// <summary>The share of the split view its list takes.</summary>
    private const double SplitShare = 0.3;

    /// <summary>The level from which the gallery's meter shows amber.</summary>
    private const double MeterWarning = 0.7;

    /// <summary>Builds the window.</summary>
    /// <returns>The window's tree.</returns>
    internal static Column Build()
    {
        var left = new Column { Grow = 1 };
        left.Add(new Label { Text = "Every element", Kind = LabelKind.Heading });
        left.Add(new InfoBar { Kind = InfoKind.Success, Title = "Saved", Message = "Your settings are kept." });
        left.Add(new InfoBar { Kind = InfoKind.Warning, Title = "Offline", Message = "Changes sync later.", IsClosable = false });
        left.Add(new Switch { Text = "Dark colours", IsOn = true });
        left.Add(new Switch { Text = "Sounds" });
        left.Add(new Link { Text = "Learn more about comfort settings" });
        var busy = new Row();
        busy.Add(new BusyIndicator { Text = "Loading" });
        busy.Add(new Label { Text = "Loading pages", Kind = LabelKind.Hint });
        left.Add(busy);
        var buttons = new Row();
        buttons.Add(new Spacer());
        buttons.Add(new Button { Text = "Cancel" });
        buttons.Add(new Button { Text = "Apply", IsDefault = true });
        left.Add(buttons);
        var right = new Column { Grow = 1 };
        right.Add(new TextField { Kind = TextFieldKind.Password, Text = "secret" });
        right.Add(new TextField { Kind = TextFieldKind.Search, Text = "comfort", Placeholder = "Search" });
        right.Add(new NumberBox { Value = FontSize, Minimum = SmallestSize, Maximum = LargestSize });
        right.Add(new SegmentedControl { Items = ["Day", "Week", "Month"], SelectedIndex = 1 });
        var body = new Row { Grow = 1, Spacing = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        body.Add(left);
        body.Add(right);
        var tools = new ToolBar();
        tools.Add(new ToolButton { Glyph = GlyphKind.Plus, ToolTip = "Add" });
        tools.Add(new ToolButton { Glyph = GlyphKind.Minus, ToolTip = "Remove" });
        tools.Add(new ToolButton { Text = "Highlight", Glyph = GlyphKind.Check, IsToggle = true, IsChecked = true });
        var status = new StatusBar();
        status.Add(new Label { Text = "Page 3 of 12" });
        status.Add(new Spacer());
        status.Add(new Label { Text = "100%" });
        var window = new Column();
        window.Add(tools);
        var middle = new Column { Grow = 1, Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        middle.Add(body);
        window.Add(middle);
        window.Add(status);
        return window;
    }

    /// <summary>Builds a window of the layout panels: a split view with a list beside expanders that hold a form grid.</summary>
    /// <returns>The window's tree.</returns>
    internal static Column BuildPanels()
    {
        var sections = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        sections.Add(new Label { Text = "Sections", Kind = LabelKind.Heading });
        sections.Add(new ListView { Items = ["Reading", Comfort, "Sounds", "Shortcuts"], SelectedIndex = 1, Grow = 1 });
        var form = new Grid();
        form.Add(new Label { Text = "Name" });
        form.Add(new TextField { Text = Comfort });
        form.Add(new Label { Text = "Text size" });
        form.Add(new NumberBox { Value = FontSize, Minimum = SmallestSize, Maximum = LargestSize });
        form.Add(new Label { Text = "Line spacing" });
        form.Add(new Slider { Value = 1 });
        form.Add(new Label { Text = "Calm colours" });
        form.Add(new Switch { IsOn = true });
        form.Add(new Label { Text = "Notes" });
        form.Add(new TextField { Kind = TextFieldKind.MultiLine, Rows = 1 + 1 + 1, Text = "Softer contrast and wider line spacing make long reading easier.\nShort lines help too." });
        var page = new Expander { Header = "Page", IsExpanded = true };
        page.Add(form);
        var advanced = new Expander { Header = "Advanced" };
        advanced.Add(new CheckBox { Text = "Hidden while closed" });
        var details = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        details.Add(page);
        details.Add(advanced);
        var split = new SplitView { Grow = 1, Position = SplitShare };
        split.Add(sections);
        split.Add(details);
        var window = new Column();
        window.Add(split);
        return window;
    }

    /// <summary>Builds a window of the data views: a tree of chapters beside a table of documents.</summary>
    /// <returns>The window's tree.</returns>
    internal static Column BuildData()
    {
        var tree = new TreeView
        {
            Roots =
            [
                new("Reading", [new("Chapter one"), new("Chapter two", [new("Notes"), new("Figures")])]),
                new(Comfort, [new("Colours"), new("Spacing")]),
                new("Shortcuts"),
            ],
        };
        tree.Expand(tree.Roots[0], true);
        tree.Expand(tree.Roots[0].Children[1], true);
        tree.SelectedNode = tree.Roots[0].Children[1].Children[0];
        var table = new Table
        {
            Columns = ["Name", "Pages", "Changed"],
            Rows =
            [
                ["Reading guide", "24", "Today"],
                ["Comfort settings", "6", "Yesterday"],
                ["Keyboard shortcuts", "3", "Monday"],
                ["Release notes for the spring update", "12", "March"],
            ],
            SelectedIndex = 1,
            SortColumn = 0,
        };
        var split = new SplitView { Grow = 1, Position = SplitShare, Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        split.Add(tree);
        split.Add(table);
        var window = new Column();
        window.Add(split);
        return window;
    }

    /// <summary>Builds a window of the navigation, feedback and display parts: a trail, closable tabs, cards, levels and an accordion.</summary>
    /// <returns>The window's tree.</returns>
    internal static Column BuildExtras()
    {
        var tabs = new TabView();
        foreach (var header in (string[])["Reading guide", "Margins"])
        {
            var page = new TabPage { Header = header, IsClosable = true };
            page.Add(new Label { Text = header });
            tabs.Add(page);
        }

        var cards = new Row();
        foreach (var name in (string[])["Handbook", "Journal"])
        {
            var card = new Card();
            card.Add(new Icon { Glyph = GlyphKind.Check, IsLarge = true, Description = "Read" });
            card.Add(new Label { Text = name, Kind = LabelKind.Heading });
            card.Add(new Label { Text = "Opened today", Kind = LabelKind.Hint });
            cards.Add(card);
        }

        var marks = new Row();
        marks.Add(new Badge { Text = "3" });
        marks.Add(new Badge { Text = "New", Kind = InfoKind.Success });
        marks.Add(new ProgressRing { Value = SplitShare });
        marks.Add(new Meter { Value = SplitShare, Warning = MeterWarning, Grow = 1 });
        var accordion = new Accordion();
        foreach (var header in (string[])["Layout", "Volume"])
        {
            var section = new Expander { Header = header, IsExpanded = header == "Layout" };
            section.Add(new Switch { Text = "Calm motion", IsOn = true });
            accordion.Add(section);
        }

        var window = new Column();
        window.Add(new Label { Text = "Library", Kind = LabelKind.Title });
        window.Add(new Breadcrumb { Items = ["Library", "Guides", "Handbook"] });
        window.Add(tabs);
        window.Add(cards);
        window.Add(marks);
        window.Add(new ProgressBar { IsIndeterminate = true });
        window.Add(new Label { Text = "The name is already used.", Kind = LabelKind.Error });
        window.Add(accordion);
        window.Add(new EmptyState { Glyph = GlyphKind.Plus, Title = "No documents open", Message = "Drop a file here to read it", Grow = 1 });
        return window;
    }

    /// <summary>Draws the window of every element into a frame and writes it as a picture beside the test binaries.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="palette">The colours.</param>
    /// <param name="file">The picture's file name.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>The host, laid out and drawn.</returns>
    internal static ValueTask<ElementHost> DrawAsync(CpuFrame frame, ControlPalette palette, string file, CancellationToken cancellationToken) =>
        DrawAsync(frame, palette, file, Build(), cancellationToken);

    /// <summary>Draws a window into a frame and writes it as a picture beside the test binaries.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="palette">The colours.</param>
    /// <param name="file">The picture's file name.</param>
    /// <param name="root">The window's tree.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>The host, laid out and drawn.</returns>
    internal static ValueTask<ElementHost> DrawAsync(CpuFrame frame, ControlPalette palette, string file, IElement root, CancellationToken cancellationToken) =>
        DrawAsync(frame, palette, file, root, static _ => { }, cancellationToken);

    /// <summary>Draws a window into a frame, after setting its host up, and writes it as a picture beside the test binaries.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="palette">The colours.</param>
    /// <param name="file">The picture's file name.</param>
    /// <param name="root">The window's tree.</param>
    /// <param name="prepare">Sets the laid-out host up before it is drawn, such as opening a popup.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>The host, laid out and drawn.</returns>
    internal static async ValueTask<ElementHost> DrawAsync(
        CpuFrame frame,
        ControlPalette palette,
        string file,
        IElement root,
        Action<ElementHost> prepare,
        CancellationToken cancellationToken)
    {
        var text = new FontTextPainter(frame.Backend.Surfaces);
        var look = new ControlLook(palette, ControlMetrics.Default, frame.Shapes, text);
        var host = ElementHost.Attach(root, look);
        try
        {
            var size = frame.Backend.Size;
            host.Resize(new(0, 0, size.Width, size.Height));
            _ = ElementLayout.Update(host);
            prepare(host);
            using (var pass = frame.Backend.BeginFrame())
            {
                pass.Clear(palette.Window.Background);
                ElementPainter.Paint(pass, host);
            }

            await frame.SaveAsync(file, cancellationToken);
            return host;
        }
        catch
        {
            host.Dispose();
            throw;
        }
    }
}
