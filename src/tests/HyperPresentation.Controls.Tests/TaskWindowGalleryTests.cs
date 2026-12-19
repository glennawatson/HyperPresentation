// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Draws a whole desktop window, with its menus, main bar, the bar of a task, a notice and icon tabs, and checks how it fits together.</summary>
public sealed class TaskWindowGalleryTests
{
    /// <summary>The width of the window.</summary>
    private const int Width = 900;

    /// <summary>The height of the window.</summary>
    private const int Height = 420;

    /// <summary>The share of the window the side panel takes.</summary>
    private const double SideShare = 0.24;

    /// <summary>The name of the test icon.</summary>
    private const string Mark = "mark";

    /// <summary>The name of the task whose bar is shown.</summary>
    private const string Drawing = "drawing";

    /// <summary>The colours of a colour menu.</summary>
    private static readonly uint[] Inks = [0xFFD03030, 0xFF30A050, 0xFF3070C0];

    /// <summary>Draws the window in a light and a dark scheme, with a menu of colours open.</summary>
    /// <param name="dark">Whether to use the dark scheme.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Window_BarsAndPanelsJoin(bool dark, CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        using var lease = set.Open(BakedBytes.Screen("Screen", BakeTarget.Vulkan, [new(Mark, BakedSamples.SquareMask(BakeTarget.Vulkan))]));
        var ink = new MenuButton { Text = "Colour", IconName = Mark };
        foreach (var color in Inks)
        {
            ink.Add(new MenuItem { Text = $"Colour {color & byte.MaxValue}", Swatch = color, Group = "ink", IsChecked = color == Inks[0] });
        }

        var root = Build(ink);
        var palette = dark ? BreezePalettes.Dark : BreezePalettes.Light;
        using var host = await ElementsGallery.DrawAsync(
            frame,
            palette,
            dark ? "elements-window-dark.png" : "elements-window-light.png",
            root,
            shown =>
            {
                shown.Look = shown.Look with { Icons = set };
                _ = ElementLayout.Update(shown);
                ElementPanels.OpenMenu(shown, ink);
            },
            cancellationToken);
        var children = root.Children;

        for (var i = 1; i < children.Count; i++)
        {
            await Assert.That(children[i].Bounds.Y).IsEqualTo(children[i - 1].Bounds.Bottom);
        }

        await Assert.That(children[^1].Bounds.Bottom).IsEqualTo(Height);
    }

    /// <summary>Builds the window.</summary>
    /// <param name="ink">The colour button of the drawing bar.</param>
    /// <returns>The window's tree.</returns>
    private static Column Build(MenuButton ink)
    {
        var menus = new MenuBar();
        foreach (var title in (string[])["_File", "_Edit", "_View", "_Help"])
        {
            var item = new MenuItem { Text = title };
            item.Add(new MenuItem { Text = "x" });
            menus.Add(item);
        }

        var main = new ToolBar();
        main.Add(new ToolButton { Text = "New", IconName = Mark });
        main.Add(new MenuButton { Text = "Open", IconName = Mark, IsSplit = true });
        main.Add(new Separator());
        main.Add(new ToolButton { Text = "Save", IconName = Mark });
        main.Add(new ToolButton { Text = "Draw", IconName = Mark, IsToggle = true, IsChecked = true });
        main.Add(new Separator());
        main.Add(new ToolButton { Text = "Undo", IconName = Mark });
        main.Add(new ToolButton { Text = "Redo", IconName = Mark, IsEnabled = false });
        var drawing = new ToolBar { Name = Drawing };
        drawing.Add(new ToolButton { Text = "Pen", IconName = Mark, IsToggle = true, IsChecked = true });
        drawing.Add(new ToolButton { Text = "Line", IconName = Mark });
        drawing.Add(new Separator());
        drawing.Add(ink);
        drawing.Add(new Spacer());
        drawing.Add(new ToolButton { Text = "Done", Glyph = GlyphKind.Check });
        var tasks = new SwitchView { Shown = Drawing };
        tasks.Add(drawing);
        var notice = new InfoBar { Kind = InfoKind.Warning, Message = "The file was changed on disk." };
        notice.Add(new Button { Text = "Reload" });
        notice.Add(new Button { Text = "Keep mine" });
        var window = new Column();
        foreach (var part in (IElement[])[menus, main, tasks, notice, Body(), Status()])
        {
            window.Add(part);
        }

        return window;
    }

    /// <summary>Builds the side panel with icon tabs beside the page.</summary>
    /// <returns>The split view.</returns>
    private static SplitView Body()
    {
        var side = new TabView { Padding = 0 };
        foreach (var header in (string[])["Contents", "Bookmarks", "Notes"])
        {
            var page = new TabPage { Header = header, IconName = Mark, ShowText = false };
            page.Add(new ListView { Items = [$"{header} one", $"{header} two", $"{header} three"], SelectedIndex = 1, Grow = 1 });
            side.Add(page);
        }

        var document = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        document.Add(new Label { Text = "Page", Kind = LabelKind.Heading });
        document.Add(new TextField { Placeholder = "Find" });
        var split = new SplitView { Grow = 1, Position = SideShare };
        split.Add(side);
        split.Add(document);
        return split;
    }

    /// <summary>Builds the status bar.</summary>
    /// <returns>The bar.</returns>
    private static StatusBar Status()
    {
        var status = new StatusBar();
        status.Add(new Label { Text = "Ready" });
        return status;
    }
}
