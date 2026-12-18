// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a steady frame of a block list showing a loaded page of long text, with and without highlights, and of a rich label set in the same typography.</summary>
public class BlockListBenchmarks
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 720;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 480;

    /// <summary>The blocks of the text.</summary>
    private const int Blocks = 2_000;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 64;

    /// <summary>Every this many blocks is a heading.</summary>
    private const int HeadingEvery = 9;

    /// <summary>The block the list is scrolled to, so the frame shows text from the middle.</summary>
    private const int Middle = 700;

    /// <summary>The frames drawn to let groups load and heights settle.</summary>
    private const int Settling = 6;

    /// <summary>The characters a line holds in the typography.</summary>
    private const int Measure = 66;

    /// <summary>The text size of the typography.</summary>
    private const double Size = 18;

    /// <summary>The line spacing of the typography.</summary>
    private const double Lines = 1.6;

    /// <summary>The paper colour of the typography.</summary>
    private const uint Paper = 0xFFF8F0E0;

    /// <summary>The ink colour of the typography.</summary>
    private const uint Ink = 0xFF2B2118;

    /// <summary>The blocks in a highlighted frame that are marked.</summary>
    private const int Marked = 12;

    /// <summary>The length of a marked run.</summary>
    private const int MarkLength = 5;

    /// <summary>The list being read aloud.</summary>
    private BlockList _reading = null!;

    /// <summary>The host of the list being read aloud.</summary>
    private ElementHost _spoken = null!;

    /// <summary>Whether the second word is marked next.</summary>
    private bool _second;

    /// <summary>The common frame backend.</summary>
    private CpuRenderBackend _cpu = null!;

    /// <summary>The backend's cached shapes.</summary>
    private ShapeCache _shapes = null!;

    /// <summary>The host of the list with no highlights.</summary>
    private ElementHost _plain = null!;

    /// <summary>The host of the list with highlights.</summary>
    private ElementHost _marked = null!;

    /// <summary>The host of the rich label.</summary>
    private ElementHost _label = null!;

    /// <summary>Creates the hosts and draws them until their groups have loaded.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _cpu = new(static (_, _, _) => { });
        _cpu.Resize(new(FrameWidth, FrameHeight));
        _shapes = new(_cpu.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, _shapes, new BlockTextPainter());
        _plain = Attach(look, Typeset(new BlockList { Source = Text() }));
        var highlighted = Typeset(new BlockList { Source = Text() });
        var marks = new TextHighlight[Marked];
        for (var i = 0; i < Marked; i++)
        {
            marks[i] = new(Middle + i, i, MarkLength);
        }

        highlighted.Highlights = marks;
        _marked = Attach(look, highlighted);
        _reading = Typeset(new BlockList { Source = Text() });
        _reading.SentenceHighlight = new TextHighlight(Middle + 1, 0, Measure);
        _spoken = Attach(look, _reading);
        _label = Attach(look, new RichLabel
        {
            Text = "A **steady** page of text with a [link](x) in it, set in the same typography as the list, wrapped over a few lines.",
            FontSize = Size,
            LineSpacing = Lines,
            MaxLineChars = Measure,
            Paper = Paper,
            Ink = Ink,
        });
        foreach (var host in new[] { _plain, _marked, _spoken, _label })
        {
            for (var i = 0; i < Settling; i++)
            {
                Paint(host);
            }
        }
    }

    /// <summary>Releases the hosts and backend.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var host in new[] { _plain, _marked, _spoken, _label })
        {
            host.Content.Dispose();
            host.Dispose();
        }

        _shapes.Dispose();
        _cpu.Dispose();
    }

    /// <summary>Draws the list with no highlights.</summary>
    [Benchmark(Baseline = true)]
    public void ListFrame() => Paint(_plain);

    /// <summary>Draws the list with highlights on the blocks on screen.</summary>
    [Benchmark]
    public void HighlightedListFrame() => Paint(_marked);

    /// <summary>Moves the word being read and draws the list, as reading aloud does at each word.</summary>
    [Benchmark]
    public void ReadingFrame()
    {
        _second = !_second;
        _reading.WordHighlight = new TextHighlight(Middle + 1, _second ? MarkLength : 0, MarkLength);
        Paint(_spoken);
    }

    /// <summary>Draws the rich label set in the list's typography.</summary>
    [Benchmark]
    public void TypesetLabelFrame() => Paint(_label);

    /// <summary>Makes the text of the list.</summary>
    /// <returns>The source.</returns>
    private static ListBlockSource Text()
    {
        var blocks = new TextBlock[Blocks];
        for (var i = 0; i < Blocks; i++)
        {
            blocks[i] = i % HeadingEvery == 0
                ? new TextBlock("Chapter heading", 1)
                : new TextBlock("The quick brown fox jumps over the lazy dog and runs on past the river bank, where the reeds lean in the wind.", 0);
        }

        return new(blocks, Group);
    }

    /// <summary>Gives a list the typography of the benchmark and scrolls it to the middle.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The same list.</returns>
    private static BlockList Typeset(BlockList list)
    {
        list.FontSize = Size;
        list.LineSpacing = Lines;
        list.MaxLineChars = Measure;
        list.Paper = Paper;
        list.Ink = Ink;
        list.Current = Middle;
        return list;
    }

    /// <summary>Attaches an element to a host the size of the frame.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The host.</returns>
    private static ElementHost Attach(ControlLook look, IElement element)
    {
        var host = ElementHost.Attach(element, look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        return host;
    }

    /// <summary>Draws one host into the shared frame backend.</summary>
    /// <param name="host">The host to draw.</param>
    private void Paint(ElementHost host)
    {
        using var pass = _cpu.BeginFrame();
        ElementPainter.Paint(pass, host);
    }
}
