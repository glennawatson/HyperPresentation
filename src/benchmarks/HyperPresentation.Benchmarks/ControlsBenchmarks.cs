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
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the Breeze controls on the CPU backend: rounded boxes placed from cached corners, a whole settings form drawn and laid
/// out, keyboard focus moved through it, and a KDE colour scheme read.
/// </summary>
public class ControlsBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The boxes drawn in one frame of rounded boxes, as many as a busy dialog shows.</summary>
    private const int Boxes = 64;

    /// <summary>The columns of the grid of boxes.</summary>
    private const int Columns = 8;

    /// <summary>The width of one box.</summary>
    private const int BoxWidth = 140;

    /// <summary>The height of one box.</summary>
    private const int BoxHeight = 32;

    /// <summary>The space between boxes.</summary>
    private const int Gap = 12;

    /// <summary>The rows of check boxes in the form.</summary>
    private const int Options = 8;

    /// <summary>The items of the long list.</summary>
    private const int ListItems = 100_000;

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The look of the controls.</summary>
    private ControlLook _look = null!;

    /// <summary>The form.</summary>
    private Column _form = null!;

    /// <summary>The form's host.</summary>
    private ElementHost _host = null!;

    /// <summary>The host of a list of a hundred thousand items.</summary>
    private ElementHost _listHost = null!;

    /// <summary>The scheme's bytes.</summary>
    private byte[] _scheme = [];

    /// <summary>Gets the Breeze Dark scheme as Plasma writes it, trimmed to the groups the reader keeps.</summary>
    private static ReadOnlySpan<byte> Scheme => """
        [ColorEffects:Disabled]
        Color=56,56,56
        [Colors:Button]
        BackgroundAlternate=30,87,116
        BackgroundNormal=41,44,48
        DecorationFocus=61,174,233
        DecorationHover=61,174,233
        ForegroundActive=61,174,233
        ForegroundInactive=161,169,177
        ForegroundLink=29,153,243
        ForegroundNegative=218,68,83
        ForegroundNeutral=246,116,0
        ForegroundNormal=252,252,252
        ForegroundPositive=39,174,96
        [Colors:View]
        BackgroundAlternate=29,31,34
        BackgroundNormal=20,22,24
        ForegroundNormal=252,252,252
        [Colors:Window]
        BackgroundAlternate=41,44,48
        BackgroundNormal=32,35,38
        ForegroundNormal=252,252,252
        [General]
        Name=Breeze Dark
        """u8;

    /// <summary>Creates the backend, the form and the scheme, and draws each frame twice so every shape is cached.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        _look = new(BreezePalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _form = Form();
        _host = ElementHost.Attach(_form, _look);
        _host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _scheme = Scheme.ToArray();

        // The CPU pass keeps the commands of this frame and the last in two lists that trade places, so two frames grow both.
        var items = new string[ListItems];
        for (var i = 0; i < ListItems; i++)
        {
            items[i] = $"Item {i}";
        }

        var listColumn = new Column();
        listColumn.Add(new ListView { Items = items, SelectedIndex = ListItems >> 1, VisibleRows = Boxes >> 1 });
        _listHost = ElementHost.Attach(listColumn, _look);
        _listHost.Resize(new(0, 0, FrameWidth, FrameHeight));
        RoundedBoxes();
        RoundedBoxes();
        LongListFrame();
        LongListFrame();
        FormFrame();
        FormFrame();
    }

    /// <summary>Releases the form, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _host.Dispose();
        _form.Dispose();
        _listHost.Content.Dispose();
        _listHost.Dispose();
        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws a frame of outlined rounded boxes, every corner already cached.</summary>
    [Benchmark]
    public void RoundedBoxes()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(BreezePalettes.Light.Window.Background);
        var button = BreezePalettes.Light.Button;
        for (var i = 0; i < Boxes; i++)
        {
            var x = Gap + ((i % Columns) * (BoxWidth + Gap));
            var y = Gap + ((i / Columns) * (BoxHeight + Gap));
            ShapePainter.Box(pass, _shapes, new(x, y, BoxWidth, BoxHeight), _look.Metrics.Radius, button.Background, button.FocusDecoration, 1);
        }
    }

    /// <summary>Draws the whole settings form, laid out already.</summary>
    [Benchmark]
    public void FormFrame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(BreezePalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _host);
    }

    /// <summary>Draws a list of a hundred thousand items; only the rows in view are drawn.</summary>
    [Benchmark]
    public void LongListFrame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(BreezePalettes.Light.Window.Background);
        ElementPainter.Paint(pass, _listHost);
    }

    /// <summary>Measures and places the whole form, as after a resize or a change of text size.</summary>
    [Benchmark]
    public void FormLayout()
    {
        _ = ElementLayout.Measure(_look, _form);
        ElementLayout.Arrange(_look, _form, new(0, 0, FrameWidth, FrameHeight));
    }

    /// <summary>Moves the keyboard one control on with Tab.</summary>
    /// <returns>Whether the form used the key.</returns>
    [Benchmark]
    public bool TabThroughForm() => ElementInput.Handle(_host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Tab, 0));

    /// <summary>Reads a KDE colour scheme.</summary>
    /// <returns>The palette.</returns>
    [Benchmark]
    public ControlPalette ReadKdeScheme() => KdeColorScheme.Read(_scheme);

    /// <summary>Builds a settings form of the controls a dialog holds.</summary>
    /// <returns>The form.</returns>
    private static Column Form()
    {
        var form = new Column { Padding = Gap };
        form.Add(new Label { Text = "Reading settings", Kind = LabelKind.Heading });
        form.Add(new TextField { Text = "Search the text", Placeholder = "Find" });
        var group = new Group { Title = "Appearance" };
        for (var i = 0; i < Options; i++)
        {
            group.Add(new CheckBox { Text = "Option with a label", IsChecked = (i & 1) == 0 });
        }

        form.Add(group);
        form.Add(new Slider { Value = Boxes });
        form.Add(new ProgressBar { Value = 1.0 / (1 + 1) });
        form.Add(new ComboBox { Items = ["Breeze Light", "Breeze Dark"], SelectedIndex = 0 });
        var buttons = new Row();
        buttons.Add(new Button { Text = "Save", IsDefault = true });
        buttons.Add(new Button { Text = "Cancel" });
        form.Add(buttons);
        return form;
    }
}
