// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text;

/// <summary>
/// Draws runs of interface text into surfaces of a render backend and keeps them, so a label is rasterised once and then
/// only placed: a frame that shows the same text again costs one placed picture. Text the bundled face covers is drawn
/// straight from it; other characters take a face from the bundled script faces or the system's fonts, found once per block
/// of characters. Widths are kept apart from pictures, so measuring for layout draws nothing. Not thread-safe: use one on the
/// thread that draws frames.
/// </summary>
[DebuggerDisplay("TextRuns: {_runs.Count} kept")]
public sealed class TextRuns : IDisposable
{
    /// <summary>The runs kept before all are let go, enough for every label of a busy window in a few colours.</summary>
    private const int Capacity = 768;

    /// <summary>The pixels of room left around a run, so anti-aliased edges are not cut.</summary>
    private const int Padding = 1;

    /// <summary>The most pixels a run's surface holds: as many as a surface of four-byte pixels can.</summary>
    private static readonly double MostRunPixels = (double)Array.MaxLength / sizeof(uint);

    /// <summary>The run of empty text.</summary>
    private static readonly TextRun Empty = new(null, 0, 0);

    /// <summary>The drawn runs.</summary>
    private readonly Dictionary<TextRunKey, TextRun> _runs = [with(Capacity)];

    /// <summary>The measured widths.</summary>
    private readonly Dictionary<TextWidthKey, int> _widths = [with(Capacity)];

    /// <summary>The path each run's glyph outlines are added to, kept and cleared for the next run.</summary>
    private readonly ImagePath _outlines = new();

    /// <summary>Lays out text that needs faces other than the bundled one.</summary>
    private readonly TextLayout _layout = new();

    /// <summary>Makes the surfaces runs are kept in.</summary>
    private readonly IRenderSurfaceFactory _surfaces;

    /// <summary>Initializes a new instance of the <see cref="TextRuns"/> class with a set of bundled faces of its own.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the runs are drawn with.</param>
    public TextRuns(IRenderSurfaceFactory surfaces)
        : this(surfaces, new BundledFaces())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextRuns"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the runs are drawn with.</param>
    /// <param name="faces">The bundled faces text is drawn with, which other text runs may share so each face is read once.</param>
    public TextRuns(IRenderSurfaceFactory surfaces, BundledFaces faces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        ArgumentNullException.ThrowIfNull(faces);
        _surfaces = surfaces;
        Faces = faces;
    }

    /// <summary>Gets the bundled faces text is drawn with.</summary>
    public BundledFaces Faces { get; }

    /// <summary>Gets the height of a line of text, from the top of its run to the bottom.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The height in pixels, with a pixel of room above and below; never negative, and at most <see cref="int.MaxValue"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int LineHeight(in TextStyle style) => LineHeightOf(FaceOf(style), style.Size);

    /// <summary>Measures text without keeping or drawing anything; it allocates nothing.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in pixels, rounded up; nothing for text of no size, as such text is not drawn.</returns>
    public int Measure(ReadOnlySpan<char> text, in TextStyle style)
    {
        if (FaceOf(style) is not { } face || text.IsEmpty || style.Size <= 0)
        {
            return 0;
        }

        // Text the bundled face has every character of needs no other face, which is nearly all window text.
        return (int)MathF.Ceiling(face.HasAll(text) ? face.Measure(text, style.Size) : _layout.Run(text, face, style.Size));
    }

    /// <summary>Gets the width of text, kept for the next time it is asked for.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in pixels.</returns>
    public int Width(string text, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        var key = new TextWidthKey(text, style);
        if (_widths.TryGetValue(key, out var width))
        {
            return width;
        }

        if (_widths.Count >= Capacity)
        {
            _widths.Clear();
        }

        width = Measure(text, style);
        _widths.Add(key, width);
        return width;
    }

    /// <summary>Gets the drawn run of text in a colour, drawing it the first time it is asked for.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <param name="color">The colour as 0xAARRGGBB.</param>
    /// <returns>The run; one without a surface for text of no size, or too large for one surface to hold.</returns>
    public TextRun Get(string text, in TextStyle style, uint color)
    {
        ArgumentNullException.ThrowIfNull(text);
        var key = new TextRunKey(text, style, color);
        if (_runs.TryGetValue(key, out var run))
        {
            return run;
        }

        if (_runs.Count >= Capacity)
        {
            Clear();
        }

        run = Draw(text, style, color);
        _runs.Add(key, run);
        return run;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Clear();

    /// <summary>Gets the height of a line of text in a face.</summary>
    /// <param name="face">The face, or <see langword="null"/> when no bundled face could be read.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The height in pixels, with a pixel of room above and below; 0 with no face, never negative, and at most <see cref="int.MaxValue"/>.</returns>
    internal static int LineHeightOf(FontFace? face, float size) =>
        face is null ? 0 : (int)Math.Clamp(Math.Ceiling((double)face.Ascent(size) + face.Descent(size)) + Padding + Padding, 0, int.MaxValue);

    /// <summary>Gets the face a style draws with: the bundled face of its family and weight, else the sans regular.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The face, or <see langword="null"/> when no bundled face could be read.</returns>
    internal FontFace? FaceOf(in TextStyle style) =>
        Faces.Get(style.Family, style.Weight == TextWeight.Strong, false) ?? Faces.Get(TextFamily.Sans, false, false);

    /// <summary>Rasterises a run into a new surface.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <param name="color">The colour.</param>
    /// <returns>The run.</returns>
    private TextRun Draw(string text, in TextStyle style, uint color)
    {
        if (FaceOf(style) is not { } face || text.Length == 0 || style.Size <= 0)
        {
            return Empty;
        }

        var size = style.Size;
        var plain = face.HasAll(text);
        var measured = plain ? face.Measure(text, size) : _layout.Run(text, face, size);
        var ascent = face.Ascent(size);
        var descent = face.Descent(size);
        if (!plain)
        {
            // A face for another script can stand taller or hang lower than the bundled one, so the surface makes room for it.
            foreach (var glyph in _layout.Placed)
            {
                ascent = MathF.Max(ascent, glyph.Font.Ascent(size) + glyph.Rise);
                descent = MathF.Max(descent, glyph.Font.Descent(size) - glyph.Rise);
            }
        }

        // A run is one surface, so text too large for any surface to hold is not drawn, as text of no size is not.
        var wide = Math.Ceiling((double)measured) + Padding + Padding;
        var high = Math.Ceiling((double)ascent + descent) + Padding + Padding;
        if (!(wide * high <= MostRunPixels))
        {
            return Empty;
        }

        var width = (int)wide;
        var height = (int)high;
        _outlines.Clear();
        var baseline = Padding + ascent;
        if (plain)
        {
            face.Draw(text, size, new(Padding, baseline), _outlines);
        }
        else
        {
            foreach (var glyph in _layout.Placed)
            {
                glyph.Font.DrawGlyph(glyph.Glyph, size, new(Padding + glyph.X, baseline - glyph.Rise), _outlines);
            }
        }

        var surface = _surfaces.Create(width, height);
        _ = surface.Write(new GlyphInk(_outlines, color), GlyphPixels.Write);
        return new(surface, width, height);
    }

    /// <summary>Disposes every kept run.</summary>
    private void Clear()
    {
        foreach (var kept in _runs)
        {
            kept.Value.Surface?.Dispose();
        }

        _runs.Clear();
    }
}
