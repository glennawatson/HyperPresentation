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
/// of characters. Widths are kept apart from pictures, so measuring for layout draws nothing. Call <see cref="Trim"/> after each
/// presented frame so runs no frame uses any more are let go. Not thread-safe: use one on the thread that draws frames.
/// </summary>
[DebuggerDisplay("TextRuns: {_runs.Count} kept")]
public sealed class TextRuns : IDisposable
{
    /// <summary>The runs kept before <see cref="Trim"/> starts letting the ones the last frame did not use go, enough for every label of a busy window in a few colours.</summary>
    private const int Capacity = 768;

    /// <summary>The pixels of room left around a run, so anti-aliased edges are not cut.</summary>
    private const int Padding = 1;

    /// <summary>The most pixels a run's surface holds: as many as a surface of four-byte pixels can.</summary>
    private static readonly double MostRunPixels = (double)Array.MaxLength / sizeof(uint);

    /// <summary>The run of empty text.</summary>
    private static readonly TextRun Empty = new(null, 0, 0);

    /// <summary>The drawn runs, each with the frame it was last asked for in.</summary>
    private readonly Dictionary<TextRunKey, Kept> _runs = [with(Capacity, TextKeyComparer.Instance)];

    /// <summary>The measured widths.</summary>
    private readonly Dictionary<TextWidthKey, int> _widths = [with(Capacity, TextKeyComparer.Instance)];

    /// <summary>The path each run's glyph outlines are added to, kept and cleared for the next run.</summary>
    private readonly ImagePath _outlines = new();

    /// <summary>Lays out text that needs faces other than the bundled one.</summary>
    private readonly TextLayout _layout = new();

    /// <summary>Makes the surfaces runs are kept in.</summary>
    private readonly IRenderSurfaceFactory _surfaces;

    /// <summary>The number of the frame being drawn.</summary>
    private int _frame;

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

    /// <summary>Gets the height of a line of text in a face.</summary>
    /// <param name="face">The face, or <see langword="null"/> when no bundled face could be read.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The height in pixels, with a pixel of room above and below; 0 with no face, never negative, and at most <see cref="int.MaxValue"/>.</returns>
    public static int LineHeightOf(FontFace? face, float size) =>
        face is null ? 0 : (int)Math.Clamp(Math.Ceiling((double)face.Ascent(size) + face.Descent(size)) + Padding + Padding, 0, int.MaxValue);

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

    /// <summary>Gets the width of text held in a buffer, kept for the next time it is asked for; text already kept is found without making a string.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in pixels.</returns>
    public int Width(ReadOnlySpan<char> text, in TextStyle style)
    {
        var widths = _widths.GetAlternateLookup<TextWidthSpanKey>();
        var key = new TextWidthSpanKey(text, style);
        if (widths.TryGetValue(key, out var width))
        {
            return width;
        }

        if (_widths.Count >= Capacity)
        {
            _widths.Clear();
        }

        width = Measure(text, style);
        _ = widths.TryAdd(key, width);
        return width;
    }

    /// <summary>Gets the drawn run of text held in a buffer; a run already kept is found without making a string, and a new one is drawn.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <param name="color">The colour as 0xAARRGGBB.</param>
    /// <returns>The run; one without a surface for text of no size, or too large for one surface to hold.</returns>
    public TextRun Get(ReadOnlySpan<char> text, in TextStyle style, uint color)
    {
        var runs = _runs.GetAlternateLookup<TextRunSpanKey>();
        var key = new TextRunSpanKey(text, style, color);
        if (runs.TryGetValue(key, out var kept))
        {
            kept.LastFrame = _frame;
            return kept.Run;
        }

        var run = Draw(text, style, color);
        _ = runs.TryAdd(key, new(run, _frame));
        return run;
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
        if (_runs.TryGetValue(key, out var kept))
        {
            kept.LastFrame = _frame;
            return kept.Run;
        }

        // A run past the capacity is kept like any other: a surface the frame has placed must live until the frame is presented.
        var run = Draw(text, style, color);
        _runs.Add(key, new(run, _frame));
        return run;
    }

    /// <summary>
    /// Ends the frame that was just drawn, and lets the runs that frame did not ask for go when more than the capacity are kept. Call it
    /// after the frame is presented, never while one is being drawn: a run the frame placed is never let go, so its surface is never
    /// disposed under a frame that still draws it.
    /// </summary>
    /// <returns><see langword="true"/> when runs were let go.</returns>
    public bool Trim()
    {
        var ended = _frame;
        _frame++;
        if (_runs.Count <= Capacity)
        {
            return false;
        }

        var removed = false;
        foreach (var (key, kept) in _runs)
        {
            if (kept.LastFrame >= ended)
            {
                continue;
            }

            // Removing while enumerating is allowed, and the enumeration goes on.
            kept.Run.Surface?.Dispose();
            _ = _runs.Remove(key);
            removed = true;
        }

        return removed;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Clear();

    /// <summary>Gets the face a style draws with: the bundled face of its family and weight, else the sans regular.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The face, or <see langword="null"/> when no bundled face could be read.</returns>
    public FontFace? FaceOf(in TextStyle style) =>
        Faces.Get(style.Family, style.Weight == TextWeight.Strong, false) ?? Faces.Get(TextFamily.Sans, false, false);

    /// <summary>Rasterises a run into a new surface.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <param name="color">The colour.</param>
    /// <returns>The run.</returns>
    private TextRun Draw(ReadOnlySpan<char> text, in TextStyle style, uint color)
    {
        if (FaceOf(style) is not { } face || text.IsEmpty || style.Size <= 0)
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
        foreach (var kept in _runs.Values)
        {
            kept.Run.Surface?.Dispose();
        }

        _runs.Clear();
    }

    /// <summary>A drawn run and the frame it was last asked for in.</summary>
    /// <param name="run">The run.</param>
    /// <param name="lastFrame">The frame the run was last asked for in.</param>
    private sealed class Kept(TextRun run, int lastFrame)
    {
        /// <summary>Gets the run.</summary>
        internal TextRun Run { get; } = run;

        /// <summary>Gets or sets the number of the frame the run was last asked for in.</summary>
        internal int LastFrame { get; set; } = lastFrame;
    }
}
