// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the key event path through the table of key bindings: turning a pressed chord into the one a control reads, finding a host
/// action, and a whole key event through the host with and without a rebound key. The first is the cost with no host bindings at all.
/// </summary>
public class KeyBindingBenchmarks
{
    /// <summary>The viewport side.</summary>
    private const int Side = 200;

    /// <summary>The number of host actions defined besides the control commands.</summary>
    private const int HostActions = 200;

    /// <summary>The number of keys on the letters used for host actions.</summary>
    private const int Letters = 26;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The host of a window with one button.</summary>
    private ElementHost _host = null!;

    /// <summary>The registry the host reads.</summary>
    private KeyBindingRegistry _registry = null!;

    /// <summary>The bindings with a rebound control command and many host actions.</summary>
    private KeyBindingSnapshot _snapshot = null!;

    /// <summary>A chord no binding holds.</summary>
    private KeyChord _unbound;

    /// <summary>The chord a control command was rebound to.</summary>
    private KeyChord _rebound;

    /// <summary>The chord of a host action.</summary>
    private KeyChord _hosted;

    /// <summary>The key event of an arrow key no binding changes.</summary>
    private WindowEvent _plainKey;

    /// <summary>The key event of the rebound chord.</summary>
    private WindowEvent _reboundKey;

    /// <summary>The key event of the host action's chord.</summary>
    private WindowEvent _hostedKey;

    /// <summary>Builds the registry, the host and the key events.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _registry = new();
        for (var i = 0; i < HostActions; i++)
        {
            _registry.Define(KeyAction.ForApp($"host.action{i}", $"Action {i}", "Host", new KeyChord((Key)((int)Key.A + (i % Letters)), (KeyModifiers)(1 + (i / Letters)))));
        }

        _rebound = new(Key.K, KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift);
        _ = _registry.Set("controls.down", [_rebound]);
        _snapshot = _registry.Snapshot;
        _unbound = new(Key.F9, KeyModifiers.None);
        _hosted = new(Key.A, KeyModifiers.Shift);
        _plainKey = KeyEvent(new(Key.Right, KeyModifiers.None));
        _reboundKey = KeyEvent(_rebound);
        _hostedKey = KeyEvent(_hosted);
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(Side, Side));
        _shapes = new(_cpu.Surfaces);
        var button = new Button { Text = "Go" };
        var root = new Column();
        root.Add(button);
        ControlLook look = new(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _host = ElementHost.Attach(root, look);
        _host.Resize(new(0, 0, Side, Side));
        _host.KeyBindings = _registry;
        _host.Focus(button);
        _ = HandledPlainKey();
        _ = HandledReboundKey();
        _ = HandledHostKey();
    }

    /// <summary>Releases the host, the registry and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Content.Dispose();
        _host.Dispose();
        _registry.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Turns a chord no binding holds into the chord a control reads, which is the same chord.</summary>
    /// <returns>The chord.</returns>
    [Benchmark(Baseline = true)]
    public KeyChord TranslateUnbound() => _snapshot.Translate(_unbound);

    /// <summary>Turns a chord a command was rebound to into the command's own chord.</summary>
    /// <returns>The chord.</returns>
    [Benchmark]
    public KeyChord TranslateRebound() => _snapshot.Translate(_rebound);

    /// <summary>Finds the host action that holds a chord, among many.</summary>
    /// <returns>The index of its binding.</returns>
    [Benchmark]
    public int FindHostAction() => _snapshot.FindHostAction(_hosted);

    /// <summary>Sends a key event no binding changes through the host to the focused control.</summary>
    /// <returns>Whether a control used it.</returns>
    [Benchmark]
    public bool HandledPlainKey() => ElementInput.Handle(_host, _plainKey);

    /// <summary>Sends the key event of a rebound command through the host.</summary>
    /// <returns>Whether a control used it.</returns>
    [Benchmark]
    public bool HandledReboundKey() => ElementInput.Handle(_host, _reboundKey);

    /// <summary>Sends the key event of a host action through the host, which signals the action.</summary>
    /// <returns>Whether it was used.</returns>
    [Benchmark]
    public bool HandledHostKey() => ElementInput.Handle(_host, _hostedKey);

    /// <summary>Makes the key event of a chord.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns>The event.</returns>
    private static WindowEvent KeyEvent(KeyChord chord) => new(WindowEventKind.KeyDown, 0, 0, (uint)chord.Key, (uint)chord.Modifiers);
}
