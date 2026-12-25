// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Splits the cost of a window's first frame in a page: building its controls, laying them out, and painting them with nothing
/// kept yet. Every call starts with empty shape and text caches, as a page does when it loads. The fonts are shared by the calls,
/// so only the first call unpacks them. Run one of these alone and read its first call to see what a page pays on its first frame.
/// </summary>
public class ColdWindowBenchmarks
{
    /// <summary>The window's width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The window's height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The space around the form.</summary>
    private const int Gap = 12;

    /// <summary>The check boxes in the form's group.</summary>
    private const int Options = 8;

    /// <summary>The canvas's name in the page.</summary>
    private const string CanvasId = "cold-window";

    /// <summary>The backend frames are drawn with.</summary>
    private IRenderBackend _backend = null!;

    /// <summary>The fonts, unpacked before any call is timed.</summary>
    private BundledFaces _faces = null!;

    /// <summary>The canvas frames are shown on.</summary>
    private PageCanvas? _canvas;

    /// <summary>Opens a WebGL 2 backend on a canvas of its own and unpacks the fonts the form uses.</summary>
    /// <exception cref="InvalidOperationException">The browser gave the canvas no WebGL 2 context.</exception>
    [GlobalSetup]
    public void Setup()
    {
        PageMethods.AddCanvas(CanvasId, FrameWidth, FrameHeight);
        _canvas = PageCanvas.Attach(CanvasId);
        _backend = new WebQuadBackend(_canvas.CreateGpuDevice(RenderBackendKind.WebGl) ?? throw new InvalidOperationException("This browser gives a canvas no WebGL 2 context."));
        _backend.Resize(new(FrameWidth, FrameHeight));
        _faces = new();
    }

    /// <summary>Releases the backend and the canvas.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _backend?.Dispose();
        _canvas?.Dispose();
        PageMethods.RemoveCanvas(CanvasId);
    }

    /// <summary>Builds the form's controls and lets them go.</summary>
    [Benchmark]
    public void Build()
    {
        using var form = Form();
    }

    /// <summary>Builds the form and lays it out, which measures its text but draws none.</summary>
    [Benchmark]
    public void Layout()
    {
        using var form = Form();
        using var shapes = new ShapeCache(_backend.Surfaces);
        using var text = new FontTextPainter(_backend.Surfaces, _faces);
        using var host = Arrange(form, new(SoftPalettes.Light, ControlMetrics.Default, shapes, text));
    }

    /// <summary>Builds the form, lays it out and paints its first frame: every shape and every label is drawn for the first time.</summary>
    [Benchmark]
    public void FirstPaint()
    {
        using var form = Form();
        using var shapes = new ShapeCache(_backend.Surfaces);
        using var text = new FontTextPainter(_backend.Surfaces, _faces);
        using var host = Arrange(form, new(SoftPalettes.Light, ControlMetrics.Default, shapes, text));
        using var pass = _backend.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, host);
    }

    /// <summary>Attaches the form to a host the size of the window and lays it out.</summary>
    /// <param name="form">The form.</param>
    /// <param name="look">The look the form is drawn with.</param>
    /// <returns>The host.</returns>
    private static ElementHost Arrange(Column form, ControlLook look)
    {
        var host = ElementHost.Attach(form, look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementLayout.Update(host);
        return host;
    }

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
        form.Add(new Slider { Value = Options });
        form.Add(new ProgressBar { Value = 1.0 / (1 + 1) });
        form.Add(new ComboBox { Items = ["Breeze Light", "Breeze Dark"], SelectedIndex = 0 });
        var buttons = new Row();
        buttons.Add(new Button { Text = "Save", IsDefault = true });
        buttons.Add(new Button { Text = "Cancel" });
        form.Add(buttons);
        return form;
    }
}
