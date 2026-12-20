// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Rendering.Cpu;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a list, a table and a tree bound to a long collection, whose rows are made when they are first looked at.</summary>
public class LazyRowsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The items in the collection.</summary>
    private const int Items = 100_000;

    /// <summary>The collection the controls show.</summary>
    private readonly ObservableCollection<string> _names = [];

    /// <summary>The bindings.</summary>
    private IDisposable[] _bindings = null!;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The window's content.</summary>
    private Row _content = null!;

    /// <summary>The window.</summary>
    private ElementHost _host = null!;

    /// <summary>Binds the controls, and draws twice so every row in view is made.</summary>
    [GlobalSetup]
    public void Setup()
    {
        for (var i = 0; i < Items; i++)
        {
            _names.Add(i.ToString(CultureInfo.InvariantCulture));
        }

        var list = new ListView { Grow = 1 };
        var table = new Table { Columns = ["Name"], Grow = 1 };
        var tree = new TreeView { Grow = 1 };
        var names = Signal.Return<IEnumerable<string?>?>(_names);
        _bindings =
        [
            ItemLists.Bind(list, names, static item => item, static _ => { }),
            ItemLists.Bind(table, names, static item => [item], static _ => { }),
            ItemTrees.Bind(tree, Signal.Return<IEnumerable<string?>?>(["Top"]), static item => item, static _ => null, static _ => { }),
        ];
        _content = new();
        _content.Add(list);
        _content.Add(table);
        _content.Add(tree);
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _host = ElementHost.Attach(_content, new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter()));
        _host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementLayout.Update(_host);
        Frame();
        Frame();
    }

    /// <summary>Releases the bindings, the window and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        for (var i = 0; i < _bindings.Length; i++)
        {
            _bindings[i].Dispose();
        }

        _host.Dispose();
        _content.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the rows in view of the three controls.</summary>
    [Benchmark]
    public void Frame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _host);
    }

    /// <summary>Adds an item at the end of the long collection, which the list and the table show, and takes it away again.</summary>
    /// <returns>The items left.</returns>
    [Benchmark]
    public int AddAndRemove()
    {
        _names.Add("Last");
        _names.RemoveAt(_names.Count - 1);
        return _names.Count;
    }
}
