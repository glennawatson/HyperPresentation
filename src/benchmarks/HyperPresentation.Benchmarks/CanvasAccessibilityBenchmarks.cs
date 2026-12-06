// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Rendering.Cpu;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures one quiet accessibility frame with focus on an ordinary or mounted canvas.</summary>
public class CanvasAccessibilityBenchmarks
{
    /// <summary>The canvas size in pixels.</summary>
    private const int Side = 300;

    /// <summary>The backing surfaces.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The ordinary canvas.</summary>
    private ElementHost _ordinary = null!;

    /// <summary>The canvas with an app-owned tree.</summary>
    private ElementHost _mounted = null!;

    /// <summary>The ordinary tree.</summary>
    private ElementAccessibility _ordinaryReader = null!;

    /// <summary>The composed tree.</summary>
    private ElementAccessibility _mountedReader = null!;

    /// <summary>The benchmark provider.</summary>
    private FocusedDocument _document = null!;

    /// <summary>Mounts both trees and publishes their first focus before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _document = new();
        _ordinary = Host(new(), look);
        _mounted = Host(new() { AccessibleContent = _document }, look);
        _ordinaryReader = ElementAccessibility.Attach(_ordinary);
        _mountedReader = ElementAccessibility.Attach(_mounted);
        _ordinaryReader.Sync();
        _mountedReader.Sync();
    }

    /// <summary>Releases the hosts, provider and backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _ordinary.Dispose();
        _mounted.Dispose();
        _ordinary.Content.Dispose();
        _mounted.Content.Dispose();
        _document.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Synchronizes an ordinary focused canvas on a steady frame.</summary>
    [Benchmark(Baseline = true)]
    public void SyncOrdinaryCanvas() => _ordinaryReader.Sync();

    /// <summary>Synchronizes the same canvas with focus inside a mounted document.</summary>
    [Benchmark]
    public void SyncMountedCanvas() => _mountedReader.Sync();

    /// <summary>Places a canvas in the benchmark window.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="look">The look shared by both cases.</param>
    /// <returns>The focused host.</returns>
    private static ElementHost Host(Canvas canvas, ControlLook look)
    {
        var host = ElementHost.Attach(canvas, look);
        host.Resize(new(0, 0, Side, Side));
        _ = ElementLayout.Update(host);
        host.Focus(canvas);
        return host;
    }

    /// <summary>A stable source snapshot that keeps focus across frames.</summary>
    private sealed class FocusedDocument : IAccessibleTree, IDisposable
    {
        /// <summary>The source change stream.</summary>
        private readonly Signal<AccessibleChange> _changes = new();

        /// <summary>The focused snapshot, allocated once.</summary>
        private readonly AccessibleNode _root = new(1, -1, AccessibleRole.Document, "Reading", string.Empty, AccessibleStates.Showing, new(0, 0, Side, Side), [], 0, 0, 0, string.Empty, [], null, 0);

        /// <inheritdoc/>
        public int RootId => _root.Id;

        /// <inheritdoc/>
        public int FocusedId => _root.Id;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes => _changes;

        /// <inheritdoc/>
        public AccessibleNode? Get(int id) => id == _root.Id ? _root : null;

        /// <inheritdoc/>
        public int HitTest(int x, int y) => _root.Id;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => id == _root.Id;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;

        /// <inheritdoc/>
        public void Dispose() => _changes.Dispose();
    }
}
