// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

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

    /// <summary>The shift of alpha in an ARGB colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The shift of red in an ARGB colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in an ARGB colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The largest channel value.</summary>
    private const uint ChannelMax = 255;

    /// <summary>The run of empty text.</summary>
    private static readonly TextRun Empty = new(null, 0, 0);

    /// <summary>The drawn runs.</summary>
    private readonly Dictionary<TextRunKey, TextRun> _runs = [with(Capacity)];

    /// <summary>The measured widths.</summary>
    private readonly Dictionary<TextWidthKey, int> _widths = [with(Capacity)];

    /// <summary>The coverage buffer runs are rasterised into, reused.</summary>
    private readonly CoverageBuffer _coverage = new();

    /// <summary>Lays out text that needs faces other than the bundled one.</summary>
    private readonly TextLayout _layout = new();

    /// <summary>Makes the surfaces runs are kept in.</summary>
    private readonly IRenderSurfaceFactory _surfaces;

    /// <summary>Initializes a new instance of the <see cref="TextRuns"/> class.</summary>
    /// <param name="surfaces">Makes surfaces for the render backend the runs are drawn with.</param>
    public TextRuns(IRenderSurfaceFactory surfaces)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        _surfaces = surfaces;
    }

    /// <summary>Gets the height of a line of text, from the top of its run to the bottom.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The height in pixels, with a pixel of room above and below.</returns>
    public static int LineHeight(in TextStyle style) =>
        FaceOf(style) is { } face ? (int)MathF.Ceiling(face.Ascent(style.Size) + face.Descent(style.Size)) + Padding + Padding : 0;

    /// <summary>Measures text without keeping or drawing anything; it allocates nothing.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in pixels, rounded up.</returns>
    public int Measure(ReadOnlySpan<char> text, in TextStyle style)
    {
        if (FaceOf(style) is not { } face || text.IsEmpty)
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
    /// <returns>The run.</returns>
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

    /// <summary>Turns coverage into premultiplied BGRA pixels of one colour.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">The coverage and the colour.</param>
    /// <returns><see langword="true"/>, as the surface always holds the run.</returns>
    internal static bool WriteInk(RenderTarget target, in TextInk ink)
    {
        var row = ArrayPool<byte>.Shared.Rent(target.Width);
        var alpha = ink.Color >> AlphaShift;
        var red = (ink.Color >> RedShift) & ChannelMax;
        var green = (ink.Color >> GreenShift) & ChannelMax;
        var blue = ink.Color & ChannelMax;
        for (var y = 0; y < target.Height; y++)
        {
            ink.Coverage.ReadRow(y, row);
            var pixels = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(y * target.Stride, target.Width * sizeof(uint)));
            for (var x = 0; x < pixels.Length; x++)
            {
                var covered = (uint)PremultipliedColor.DivideBy255((int)(row[x] * alpha));
                pixels[x] = (covered << AlphaShift) | (Scale(red, covered) << RedShift) | (Scale(green, covered) << GreenShift) | Scale(blue, covered);
            }
        }

        ArrayPool<byte>.Shared.Return(row);
        return true;
    }

    /// <summary>Gets the face a style draws with: the bundled face of its family and weight, else the sans regular.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The face, or <see langword="null"/> when no bundled face could be read.</returns>
    internal static FontFace? FaceOf(in TextStyle style) =>
        BundledFaces.Get(style.Family, style.Weight == TextWeight.Strong, false) ?? BundledFaces.Get(TextFamily.Sans, false, false);

    /// <summary>Premultiplies a channel.</summary>
    /// <param name="channel">The channel.</param>
    /// <param name="alpha">The alpha.</param>
    /// <returns>The premultiplied channel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint Scale(uint channel, uint alpha) => (uint)PremultipliedColor.DivideBy255((int)(channel * alpha));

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

        var width = (int)MathF.Ceiling(measured) + Padding + Padding;
        var height = (int)MathF.Ceiling(ascent + descent) + Padding + Padding;
        _coverage.Reset(width, height);
        var baseline = Padding + ascent;
        if (plain)
        {
            face.Draw(text, size, new(Padding, baseline), _coverage);
        }
        else
        {
            foreach (var glyph in _layout.Placed)
            {
                glyph.Font.DrawGlyph(glyph.Glyph, size, new(Padding + glyph.X, baseline - glyph.Rise), _coverage);
            }
        }

        var surface = _surfaces.Create(width, height);
        _ = surface.Write(new TextInk(_coverage, color), WriteInk);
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
