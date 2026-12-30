// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperCodecs.Imaging;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Text;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Splits what one label costs to draw the first time into its parts, since a page's start is mostly labels drawn the first time:
/// unpacking the bundled face, reading it, measuring the text, turning it into outlines, and filling the outlines into pixels.
/// </summary>
public class LabelCostBenchmarks
{
    /// <summary>The resource name of the face window text is drawn in.</summary>
    private const string FaceName = "HyperPresentation.Text.Faces.Arimo-Regular.ttf.z";

    /// <summary>The label, the length of a usual one.</summary>
    private const string Label = "Save a copy under a new name";

    /// <summary>The label's size in pixels.</summary>
    private const float Size = 16;

    /// <summary>The label's colour.</summary>
    private const uint Ink = 0xFF22262B;

    /// <summary>The label surface's width.</summary>
    private const int Width = 256;

    /// <summary>The label surface's height.</summary>
    private const int Height = 24;

    /// <summary>Where the label's baseline starts on its surface.</summary>
    private static readonly TextOrigin Origin = new(1, Size);

    /// <summary>The outlines of the label, built again by one benchmark and filled by another.</summary>
    private readonly ImagePath _outlines = new();

    /// <summary>The unpacked face file.</summary>
    private byte[] _file = [];

    /// <summary>The face.</summary>
    private FontFace _face = null!;

    /// <summary>The surface the label is filled into.</summary>
    private CpuPixelSurface _surface = null!;

    /// <summary>Opens the face and builds the outlines once.</summary>
    /// <exception cref="InvalidOperationException">The bundled face is missing or cannot be read.</exception>
    [GlobalSetup]
    public void Setup()
    {
        _file = BundledFaces.Unpack(FaceName) ?? throw new InvalidOperationException("The bundled face is missing.");
        _face = FontFace.Open(_file, 0) ?? throw new InvalidOperationException("The bundled face cannot be read.");
        _surface = new(Width, Height);
        _ = Outline();
    }

    /// <summary>Lets go of the surface.</summary>
    [GlobalCleanup]
    public void Cleanup() => _surface?.Dispose();

    /// <summary>Unpacks the bundled face from the text the build wrote it as.</summary>
    /// <returns>The size of the face file.</returns>
    [Benchmark]
    public int UnpackFace() => BundledFaces.Unpack(FaceName)!.Length;

    /// <summary>Reads the face's tables.</summary>
    /// <returns>Whether the face was read.</returns>
    [Benchmark]
    public bool OpenFace() => FontFace.Open(_file, 0) is not null;

    /// <summary>Measures the label.</summary>
    /// <returns>The label's width.</returns>
    [Benchmark]
    public float Measure() => _face.Measure(Label, Size);

    /// <summary>Turns the label into outlines.</summary>
    /// <returns>The outlines.</returns>
    [Benchmark]
    public ImagePath Outline()
    {
        _outlines.Clear();
        _face.Draw(Label, Size, Origin, _outlines);
        return _outlines;
    }

    /// <summary>Fills the label's outlines into pixels.</summary>
    /// <returns>Whether the surface took the pixels.</returns>
    [Benchmark]
    public bool Fill() => _surface.Write(new GlyphInk(_outlines, Ink), GlyphPixels.Write);

    /// <summary>Clears the label's surface, which a fill does first.</summary>
    /// <returns>Whether the surface took the pixels.</returns>
    [Benchmark]
    public bool ClearSurface() => _surface.Write(0, static (target, in _) =>
    {
        target.Pixels.Clear();
        return true;
    });
}
