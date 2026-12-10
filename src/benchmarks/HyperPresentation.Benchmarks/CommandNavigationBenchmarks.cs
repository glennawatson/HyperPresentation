// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures wrapped commands, long popup menus and a bounded tab strip on the same backend.</summary>
public class CommandNavigationBenchmarks
{
    /// <summary>The narrow viewport width.</summary>
    private const int Width = 560;

    /// <summary>The viewport height.</summary>
    private const int Height = 300;

    /// <summary>The number of items in a long menu or strip.</summary>
    private const int Many = 200;

    /// <summary>The number of toolbar commands.</summary>
    private const int Commands = 12;

    /// <summary>The width reserved for title-bar controls.</summary>
    private const int Reserved = 100;

    /// <summary>The shared frame backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The shared shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>A simple, unwrapped command bar.</summary>
    private ElementHost _plain = null!;

    /// <summary>The matching command bar with wrapping and app icons.</summary>
    private ElementHost _wrapped = null!;

    /// <summary>The popup host.</summary>
    private ElementHost _menu = null!;

    /// <summary>The document tabs host.</summary>
    private ElementHost _tabs = null!;

    /// <summary>Builds the controls and warms the frame and shape caches.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(Width, Height));
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _plain = Host(Bar(false), look);
        _wrapped = Host(Bar(true), look);
        var menu = new MenuBar();
        var title = new MenuItem { Text = "Documents" };
        menu.Add(title);
        var tabs = new TabView { TabStripTrailingSpace = Reserved, CanReorderTabs = true };
        for (var i = 0; i < Many; i++)
        {
            title.Add(new MenuItem { Text = "Document command" });
            tabs.Add(new TabPage { Header = "Document tab", IsClosable = true });
        }

        _menu = Host(menu, look);
        _menu.OpenMenusOnHover = false;
        _ = ElementLayout.Update(_menu);
        _ = ElementMenus.OpenFirst(_menu);
        _ = ElementMenus.Key(_menu, Key.End);
        _tabs = Host(tabs, look);
        tabs.SelectedIndex = Many - 1;
        PlainBarFrame();
        WrappedBarFrame();
        LongMenuFrame();
        BoundedTabsFrame();
    }

    /// <summary>Releases the controls and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _menu.CloseMenus();
        var hosts = new[] { _plain, _wrapped, _menu, _tabs };
        foreach (var host in hosts)
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the matching bar with built-in glyphs and one row.</summary>
    [Benchmark(Baseline = true)]
    public void PlainBarFrame() => Paint(_plain);

    /// <summary>Draws all commands wrapped into rows with app-provided icons.</summary>
    [Benchmark]
    public void WrappedBarFrame() => Paint(_wrapped);

    /// <summary>Draws the visible rows at the end of a long popup.</summary>
    [Benchmark]
    public void LongMenuFrame() => Paint(_menu);

    /// <summary>Draws document tabs scrolled to the last selected header.</summary>
    [Benchmark]
    public void BoundedTabsFrame() => Paint(_tabs);

    /// <summary>Places a set of commands in a vertical stack so wrapped rows get measured height.</summary>
    /// <param name="wrap">Whether to wrap and use app icons rather than built-in glyphs.</param>
    /// <returns>The root.</returns>
    private static Column Bar(bool wrap)
    {
        var bar = new ToolBar { Wrap = wrap };
        var icon = new MarkIcon();
        for (var i = 0; i < Commands; i++)
        {
            bar.Add(new ToolButton { Text = "Document action", Glyph = GlyphKind.Check, Icon = wrap ? icon : null });
        }

        var root = new Column();
        root.Add(bar);
        return root;
    }

    /// <summary>Puts a control in the common viewport.</summary>
    /// <param name="element">The control tree.</param>
    /// <param name="look">The shared look.</param>
    /// <returns>The element host.</returns>
    private static ElementHost Host(IElement element, ControlLook look)
    {
        var host = ElementHost.Attach(element, look);
        host.Resize(new(0, 0, Width, Height));
        return host;
    }

    /// <summary>Draws a frame for the given case.</summary>
    /// <param name="host">The control host.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        ElementPainter.Paint(pass, host);
    }

    /// <summary>A small application-drawn icon.</summary>
    private sealed class MarkIcon : IToolIcon
    {
        /// <inheritdoc/>
        public void Paint(IFramePass pass, in LayoutRect bounds, uint foreground) => pass.FillRect(bounds, foreground);
    }
}
