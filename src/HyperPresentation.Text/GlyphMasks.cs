// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text;

/// <summary>
/// Keeps each glyph filled once, as coverage, so a label is put together by copying glyphs and not by filling its outlines again.
/// Filling is by far the most costly part of drawing text, most of all where code is interpreted, as in a browser page. A glyph
/// is kept for each quarter pixel its pen can sit at, which keeps the spacing of text even. Its outline is read from the face
/// once and kept too, so the other quarter pixels only fill it again.
/// </summary>
/// <param name="filler">What fills outlines for the backend, or <see langword="null"/> to fill them in managed code.</param>
[DebuggerDisplay("GlyphMasks: {_masks.Count} kept in {_used} bytes")]
public sealed class GlyphMasks(ICoverageFiller? filler)
{
    /// <summary>The bits that count the places inside a pixel: two, so a pen sits at a quarter of a pixel.</summary>
    public static readonly int StepBits = 2;

    /// <summary>The places inside a pixel, each way, a pen is moved to before its glyph is filled.</summary>
    public static readonly int Steps = 1 << StepBits;

    /// <summary>The bits of a count of steps that say the place inside a pixel.</summary>
    public static readonly int StepMask = Steps - 1;

    /// <summary>The numbers that say one point of an edge.</summary>
    private const int PointNumbers = 2;

    /// <summary>How many times larger a store is made when it is full.</summary>
    private const int Growth = 2;

    /// <summary>The bytes of coverage kept before everything is thrown away to start again.</summary>
    private const int MostBytes = 4 << 20;

    /// <summary>The numbers of outline kept before everything is thrown away to start again.</summary>
    private const int MostNumbers = 1 << 20;

    /// <summary>The bytes the coverage store starts with.</summary>
    private const int FirstBytes = 64 << 10;

    /// <summary>The numbers the outline store starts with.</summary>
    private const int FirstNumbers = 16 << 10;

    /// <summary>The bytes of one pixel a managed fill writes.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The byte of a pixel that holds its alpha, which is the coverage of a fill in opaque white.</summary>
    private const int AlphaByte = 3;

    /// <summary>The colour a managed fill uses, so a pixel's alpha is its coverage.</summary>
    private static readonly ImageColor Opaque = new(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);

    /// <summary>The kept glyphs.</summary>
    private readonly Dictionary<GlyphMaskKey, GlyphMask> _masks = [];

    /// <summary>The kept outlines.</summary>
    private readonly Dictionary<GlyphOutlineKey, GlyphOutline> _outlines = [];

    /// <summary>The path a glyph is read into, and a managed fill is made from.</summary>
    private readonly ImagePath _path = new();

    /// <summary>The coverage of every kept glyph, one after another.</summary>
    private byte[] _coverage = new byte[FirstBytes];

    /// <summary>The edges of every kept outline, one after another.</summary>
    private float[] _edges = new float[FirstNumbers];

    /// <summary>The bytes of the coverage store in use.</summary>
    private int _used;

    /// <summary>The numbers of the outline store in use.</summary>
    private int _numbers;

    /// <summary>Throws everything kept away once it holds more than its share of memory. Call it between labels, never inside one.</summary>
    public void Trim()
    {
        if (_used <= MostBytes && _numbers <= MostNumbers)
        {
            return;
        }

        _masks.Clear();
        _outlines.Clear();
        _used = 0;
        _numbers = 0;
    }

    /// <summary>Gets a glyph's coverage, filling it the first time.</summary>
    /// <param name="face">The face.</param>
    /// <param name="glyph">The glyph's number in the face.</param>
    /// <param name="size">The size in pixels.</param>
    /// <param name="stepX">The pen's horizontal place inside its pixel, in steps.</param>
    /// <param name="stepY">The baseline's vertical place inside its pixel, in steps.</param>
    /// <returns>The glyph, good until the next <see cref="Trim"/>.</returns>
    public GlyphMask Get(FontFace face, int glyph, float size, int stepX, int stepY)
    {
        ArgumentNullException.ThrowIfNull(face);
        var key = new GlyphMaskKey(face, glyph, size, stepX + (stepY * Steps));
        if (_masks.TryGetValue(key, out var mask))
        {
            return mask;
        }

        mask = Fill(face, glyph, size, (float)stepX / Steps, (float)stepY / Steps);
        _masks.Add(key, mask);
        return mask;
    }

    /// <summary>Gets the coverage of a kept glyph, row after row.</summary>
    /// <param name="mask">The glyph.</param>
    /// <returns>One byte for each pixel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<byte> CoverageOf(in GlyphMask mask) => _coverage.AsSpan(mask.Start, mask.Width * mask.Height);

    /// <summary>Makes room in a store.</summary>
    /// <typeparam name="T">What the store holds.</typeparam>
    /// <param name="store">The store, replaced by a larger one when it is full.</param>
    /// <param name="used">How much of the store is in use, raised by the room made.</param>
    /// <param name="count">The room needed.</param>
    /// <returns>Where the room starts.</returns>
    private static int Reserve<T>(ref T[] store, ref int used, int count)
    {
        var start = used;
        if (start + count > store.Length)
        {
            Array.Resize(ref store, Math.Max(store.Length * Growth, start + count));
        }

        used = start + count;
        return start;
    }

    /// <summary>Fills a glyph and keeps its coverage.</summary>
    /// <param name="face">The face.</param>
    /// <param name="glyph">The glyph's number in the face.</param>
    /// <param name="size">The size in pixels.</param>
    /// <param name="penX">The pen's horizontal place inside its pixel.</param>
    /// <param name="penY">The baseline's vertical place inside its pixel.</param>
    /// <returns>The glyph.</returns>
    private GlyphMask Fill(FontFace face, int glyph, float size, float penX, float penY)
    {
        var outline = OutlineOf(face, glyph, size);
        if (outline.Length == 0)
        {
            return default;
        }

        var (firstColumn, firstRow) = ((int)MathF.Floor(outline.Left + penX), (int)MathF.Floor(outline.Top + penY));
        var width = (int)MathF.Ceiling(outline.Right + penX) - firstColumn;
        var height = (int)MathF.Ceiling(outline.Bottom + penY) - firstRow;

        // An outline with no area, or a damaged one that reaches too far to keep, has no ink.
        if (width <= 0 || height <= 0 || (long)width * height > MostBytes)
        {
            return default;
        }

        var start = Reserve(ref _coverage, ref _used, width * height);
        var coverage = _coverage.AsSpan(start, width * height);
        var edges = _edges.AsSpan(outline.Start, outline.Length);
        var shift = new Vector2(penX - firstColumn, penY - firstRow);
        if (filler?.TryFill(edges, shift.X, shift.Y, width, height, coverage) != true)
        {
            FillManaged(edges, shift, width, height, coverage);
        }

        return new(firstColumn, firstRow, width, height, start);
    }

    /// <summary>Gets a glyph's outline with its pen at the origin, reading it from the face the first time.</summary>
    /// <param name="face">The face.</param>
    /// <param name="glyph">The glyph's number in the face.</param>
    /// <param name="size">The size in pixels.</param>
    /// <returns>The outline.</returns>
    private GlyphOutline OutlineOf(FontFace face, int glyph, float size)
    {
        var key = new GlyphOutlineKey(face, glyph, size);
        if (_outlines.TryGetValue(key, out var outline))
        {
            return outline;
        }

        _path.Clear();
        face.DrawGlyph(glyph, size, default, _path);
        var read = MemoryMarshal.Cast<ImagePathSegment, float>(_path.GetSegments());
        if (!read.IsEmpty)
        {
            var (left, top, right, bottom) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            for (var at = 0; at < read.Length; at += PointNumbers)
            {
                left = MathF.Min(left, read[at]);
                right = MathF.Max(right, read[at]);
                top = MathF.Min(top, read[at + 1]);
                bottom = MathF.Max(bottom, read[at + 1]);
            }

            var start = Reserve(ref _edges, ref _numbers, read.Length);
            read.CopyTo(_edges.AsSpan(start));
            outline = new(start, read.Length, left, top, right, bottom);
        }

        _outlines.Add(key, outline);
        return outline;
    }

    /// <summary>Fills an outline in managed code: in opaque white, so each pixel's alpha is its coverage.</summary>
    /// <param name="edges">The outline's edges.</param>
    /// <param name="shift">What moves the outline inside the coverage.</param>
    /// <param name="width">The coverage's width.</param>
    /// <param name="height">The coverage's height.</param>
    /// <param name="coverage">Receives the coverage.</param>
    private void FillManaged(ReadOnlySpan<float> edges, Vector2 shift, int width, int height, Span<byte> coverage)
    {
        _path.Clear();
        var end = new Vector2(float.NaN);
        foreach (var edge in MemoryMarshal.Cast<float, ImagePathSegment>(edges))
        {
            // An edge that does not start where the last one ended starts a new outline. The first never does: nothing equals NaN.
            if (edge.From != end)
            {
                _ = _path.MoveTo(edge.From);
            }

            end = edge.To;
            _ = _path.LineTo(end);
        }

        var bytes = width * height * BytesPerPixel;
        var rented = ArrayPool<byte>.Shared.Rent(bytes);
        try
        {
            var pixels = rented.AsSpan(0, bytes);
            pixels.Clear();

            // A glyph is filled whole once it starts, so the fill takes no cancellation.
            ImageShapes.Fill(pixels, new(new(width, height), width * BytesPerPixel), _path, Matrix3x2.CreateTranslation(shift), Opaque, ImageFillRule.NonZero, CancellationToken.None);
            for (var at = 0; at < coverage.Length; at++)
            {
                coverage[at] = pixels[(at * BytesPerPixel) + AlphaByte];
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
