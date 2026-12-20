// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the controls that hold others on the CPU backend: a dock panel of a menu bar, tool bar, status bar and navigation view, a wrap
/// panel of tags, a scroll view, a tile view, a carousel and a property grid, their layout, and the wheel and keyboard moving through them.
/// </summary>
public class ContainerControlsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The tags in the wrap panel.</summary>
    private const int Tags = 60;

    /// <summary>The labels in the scroll view.</summary>
    private const int ScrolledLabels = 400;

    /// <summary>The tiles in the tile view.</summary>
    private const int TileCount = 5_000;

    /// <summary>The width of a tile, in pixels.</summary>
    private const int TileWidth = 96;

    /// <summary>The pages of the navigation view.</summary>
    private const int NavigationPages = 6;

    /// <summary>The slides of the carousel.</summary>
    private const int Slides = 5;

    /// <summary>The properties of the grid.</summary>
    private const int Properties = 24;

    /// <summary>The kinds of property the grid cycles through.</summary>
    private const int PropertyKinds = 4;

    /// <summary>The wheel's movement for one notch.</summary>
    private const int DragStep = 120;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The window's tree: the docked bars and, in the room left, the other containers.</summary>
    private DockPanel _window = null!;

    /// <summary>The window.</summary>
    private ElementHost _host = null!;

    /// <summary>The tile view the keyboard walks.</summary>
    private TileView _tiles = null!;

    /// <summary>The scroll view the wheel turns.</summary>
    private ScrollView _scroll = null!;

    /// <summary>Creates the backend and the window, and draws each frame twice so every shape is cached.</summary>
    /// <exception cref="InvalidOperationException">The window does not use a key or the wheel the benchmarks send it.</exception>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _tiles = Tiles();
        _scroll = Scroll();
        _window = Window(_scroll, _tiles);
        _host = ElementHost.Attach(_window, _look);
        _host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementLayout.Update(_host);
        _host.Focus(_tiles);

        if (!TileKeys() || !WheelDown() || !DragScrollBar())
        {
            throw new InvalidOperationException("The window did not use the keys, wheel and drag the benchmarks send it.");
        }

        Frame();
        Frame();
    }

    /// <summary>Releases the window, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Dispose();
        _window.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the whole window of containers, laid out already.</summary>
    [Benchmark]
    public void Frame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _host);
    }

    /// <summary>Measures and places the window, as after a resize or a change of text size.</summary>
    [Benchmark]
    public void Layout()
    {
        _ = ElementLayout.Measure(_look, _window);
        ElementLayout.Arrange(_look, _window, new(0, 0, FrameWidth, FrameHeight));
    }

    /// <summary>Moves the tile view's choice one tile on with Right and back with Left.</summary>
    /// <returns>Whether the tile view used both keys.</returns>
    [Benchmark]
    public bool TileKeys()
    {
        _host.Focus(_tiles);
        var next = ElementInput.KeyDown(_host, new(Key.Right, KeyModifiers.None));
        var back = ElementInput.KeyDown(_host, new(Key.Left, KeyModifiers.None));
        return next && back;
    }

    /// <summary>Turns the wheel a notch down over the scroll view and a notch back up.</summary>
    /// <returns>Whether the scroll view used both notches.</returns>
    [Benchmark]
    public bool WheelDown()
    {
        var bounds = _scroll.Bounds;
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        _ = ElementInput.PointerMoved(_host, new(x, y, PointerButtons.None, KeyModifiers.None));
        var down = ElementInput.Scrolled(_host, new(0, -1, KeyModifiers.None));
        var up = ElementInput.Scrolled(_host, new(0, 1, KeyModifiers.None));
        return down && up;
    }

    /// <summary>Takes the thumb of the scroll view's bar, drags it down and back, and lets it go.</summary>
    /// <returns>Whether the bar used the whole drag.</returns>
    [Benchmark]
    public bool DragScrollBar()
    {
        var bounds = _scroll.Bounds;
        var x = (int)bounds.Right - 1 - 1;
        var y = (int)bounds.Y + 1 + 1;
        var taken = ElementInput.PointerDown(_host, Left(x, y));
        var down = ElementInput.PointerMoved(_host, Left(x, y + DragStep));
        var back = ElementInput.PointerMoved(_host, Left(x, y));
        return taken && down && back && ElementInput.PointerUp(_host, Left(x, y));
    }

    /// <summary>Builds the dock panel: a menu bar, tool bar and status bar docked to its edges, a navigation view on the left and the rest in the room left.</summary>
    /// <param name="scroll">The scroll view.</param>
    /// <param name="tiles">The tile view.</param>
    /// <returns>The window's tree.</returns>
    private static DockPanel Window(ScrollView scroll, TileView tiles)
    {
        var file = new MenuItem { Text = "File" };
        file.Add(new MenuItem { Text = "Open" });
        file.Add(new MenuItem { Text = "Save" });
        var menus = new MenuBar { Dock = DockSide.Top };
        menus.Add(file);
        menus.Add(new MenuItem { Text = "View" });

        var tools = new ToolBar { Dock = DockSide.Top };
        foreach (var text in (string[])["Open", "Save", "Print", "Find"])
        {
            tools.Add(new ToolButton { Text = text, ShowText = true });
        }

        var status = new StatusBar { Dock = DockSide.Bottom };
        status.Add(new Label { Text = "Page 12 of 40" });

        var navigation = new NavigationView { Dock = DockSide.Left };
        for (var i = 0; i < NavigationPages; i++)
        {
            var page = new Label { Text = "Page" };
            navigation.Add(page);
        }

        var wrap = new WrapPanel();
        for (var i = 0; i < Tags; i++)
        {
            wrap.Add(new Tag { Text = $"Tag {i}", IsRemovable = true });
        }

        var carousel = new Carousel { Grow = 1 };
        for (var i = 0; i < Slides; i++)
        {
            carousel.Add(new Label { Text = $"Slide {i}" });
        }

        var grid = new PropertyGrid { Properties = PropertyItems() };
        var window = new DockPanel();
        window.Add(menus);
        window.Add(tools);
        window.Add(status);
        window.Add(navigation);
        window.Add(wrap);
        window.Add(scroll);
        window.Add(tiles);
        window.Add(carousel);
        window.Add(grid);
        return window;
    }

    /// <summary>Builds the scroll view of labels, taller than the view.</summary>
    /// <returns>The scroll view.</returns>
    private static ScrollView Scroll()
    {
        var column = new Column();
        for (var i = 0; i < ScrolledLabels; i++)
        {
            column.Add(new Label { Text = $"Line {i} of the scrolled text" });
        }

        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(column);
        return scroll;
    }

    /// <summary>Builds the tile view of captions with no pictures.</summary>
    /// <returns>The tile view.</returns>
    private static TileView Tiles()
    {
        var tiles = new Tile[TileCount];
        for (var i = 0; i < TileCount; i++)
        {
            tiles[i] = new($"Page {i}", null);
        }

        return new() { Tiles = tiles, TileSize = TileWidth, SelectedIndex = TileCount >> 1, Grow = 1 };
    }

    /// <summary>Builds the properties of the grid: text, numbers, toggles and choices.</summary>
    /// <returns>The properties.</returns>
    private static IPropertyItem[] PropertyItems()
    {
        var items = new IPropertyItem[Properties];
        for (var i = 0; i < Properties; i++)
        {
            var name = $"Setting {i}";
            items[i] = (i % PropertyKinds) switch
            {
                0 => new PropertyItem<string>(name, static () => "Calm", static _ => { }, PropertyEditors.Text) { Category = "Reading" },
                1 => new PropertyItem<int>(name, static () => 1, static _ => { }, new NumberPropertyEditor<int>()) { Category = "Reading" },
                1 + 1 => new PropertyItem<bool>(name, static () => true, static _ => { }, PropertyEditors.Toggle) { Category = "Comfort" },
                _ => new PropertyItem<int>(name, static () => 0, static _ => { }, PropertyEditors.Choice<int>(new("Soft", 0), new("Sharp", 1))) { Category = "Comfort" },
            };
        }

        return items;
    }

    /// <summary>Makes a pointer with the left button.</summary>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns>The pointer.</returns>
    private static PointerInput Left(int x, int y) => new(x, y, PointerButtons.Left, KeyModifiers.None);
}
