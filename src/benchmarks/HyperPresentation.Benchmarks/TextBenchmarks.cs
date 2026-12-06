// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Text;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures HyperPresentation's own text on the CPU backend: measuring a label for layout, measuring the start of a field's text for its
/// caret, a frame of kept labels placed, and a label rasterised from its outlines the first time it is drawn.
/// </summary>
public class TextBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>The text size in pixels.</summary>
    private const int Size = 14;

    /// <summary>The labels a busy window shows.</summary>
    private const int Labels = 40;

    /// <summary>The space between rows of labels.</summary>
    private const int Pitch = 18;

    /// <summary>The characters of a field's text measured for its caret.</summary>
    private const int CaretAt = 18;

    /// <summary>The ink.</summary>
    private const uint Ink = 0xFF22262B;

    /// <summary>The paper.</summary>
    private const uint Paper = 0xFFF4F5F7;

    /// <summary>A label of the length a button or menu row shows.</summary>
    private const string Label = "Save a copy under a new name";

    /// <summary>The CPU backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The text painter, with the labels kept.</summary>
    private FontTextPainter _painter = null!;

    /// <summary>The runs a first-draw benchmark rasterises into, emptied each time.</summary>
    private TextRuns _fresh = null!;

    /// <summary>The labels of the frame.</summary>
    private string[] _labels = [];

    /// <summary>Gets the style of the labels.</summary>
    private static TextStyle Style => new(Size, TextWeight.Normal);

    /// <summary>Creates the backend and draws the labels once so they are kept.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _painter = new(_cpu.Surfaces);
        _fresh = new(_cpu.Surfaces);
        _labels = new string[Labels];
        for (var i = 0; i < Labels; i++)
        {
            _labels[i] = $"{Label} {i}";
        }

        KeptLabelsFrame();
        KeptLabelsFrame();
    }

    /// <summary>Releases the text and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _painter.Dispose();
        _fresh.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Measures a label whose width is kept, as layout does each time it runs.</summary>
    /// <returns>The width.</returns>
    [Benchmark]
    public double MeasureKeptLabel() => _painter.Measure(Label, Style);

    /// <summary>Measures the start of a field's text, as placing its caret does.</summary>
    /// <returns>The width.</returns>
    [Benchmark]
    public double MeasureCaretPrefix() => _painter.Measure(Label, CaretAt, Style);

    /// <summary>Draws a frame of forty kept labels.</summary>
    [Benchmark]
    public void KeptLabelsFrame()
    {
        using var pass = _cpu.BeginFrame();
        pass.Clear(Paper);
        for (var i = 0; i < _labels.Length; i++)
        {
            _painter.Draw(pass, _labels[i], Pitch, Pitch * i, Ink, Style);
        }
    }

    /// <summary>Rasterises a label from its outlines, as the first frame that shows it does.</summary>
    /// <returns>The run's width.</returns>
    [Benchmark]
    public int RasteriseLabel()
    {
        _fresh.Dispose();
        return _fresh.Get(Label, Style, Ink).Width;
    }
}
