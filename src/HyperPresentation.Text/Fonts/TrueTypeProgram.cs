// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Text.Fonts;

/// <summary>
/// A TrueType or OpenType font program, including the first face of a collection. Glyph outlines come from the 'glyf'
/// table, or from the 'CFF ' table of an OpenType CFF font. Damaged or missing tables give empty outlines and zero
/// metrics rather than errors.
/// </summary>
[DebuggerDisplay("TrueTypeProgram: {GlyphCount} glyphs")]
internal sealed class TrueTypeProgram
{
    /// <summary>The composite flag for 16-bit arguments.</summary>
    private const int ArgsAreWords = 0x0001;

    /// <summary>The composite flag for offsets rather than point numbers.</summary>
    private const int ArgsAreXYValues = 0x0002;

    /// <summary>The composite flag for one uniform scale.</summary>
    private const int HasScale = 0x0008;

    /// <summary>The composite flag that another component follows.</summary>
    private const int MoreComponents = 0x0020;

    /// <summary>The composite flag for separate x and y scales.</summary>
    private const int HasXYScale = 0x0040;

    /// <summary>The composite flag for a 2x2 matrix.</summary>
    private const int HasTwoByTwo = 0x0080;

    /// <summary>The composite flag that scales the offset by the component's matrix.</summary>
    private const int ScaledOffset = 0x0800;

    /// <summary>The composite flag that leaves the offset unscaled.</summary>
    private const int UnscaledOffset = 0x1000;

    /// <summary>The size of a component's flags and glyph index.</summary>
    private const int ComponentHeader = 4;

    /// <summary>The size of one 2.14 value.</summary>
    private const int F2Dot14Size = 2;

    /// <summary>The size of the two-value scale.</summary>
    private const int XYScaleSize = 4;

    /// <summary>The size of the 2x2 matrix.</summary>
    private const int TwoByTwoSize = 8;

    /// <summary>The index of the third 2x2 value.</summary>
    private const int ThirdValue = 2;

    /// <summary>The index of the fourth 2x2 value.</summary>
    private const int FourthValue = 3;

    /// <summary>The units per em assumed when the 'head' table is missing or damaged.</summary>
    private const int DefaultUnitsPerEm = 1000;

    /// <summary>The smallest valid units per em.</summary>
    private const int MinUnitsPerEm = 16;

    /// <summary>The largest valid units per em.</summary>
    private const int MaxUnitsPerEm = 16_384;

    /// <summary>The offset of unitsPerEm in 'head'.</summary>
    private const int HeadUnitsPerEm = 18;

    /// <summary>The offset of xMin in 'head'.</summary>
    private const int HeadXMin = 36;

    /// <summary>The offset of yMin in 'head'.</summary>
    private const int HeadYMin = 38;

    /// <summary>The offset of xMax in 'head'.</summary>
    private const int HeadXMax = 40;

    /// <summary>The offset of yMax in 'head'.</summary>
    private const int HeadYMax = 42;

    /// <summary>The offset of indexToLocFormat in 'head'.</summary>
    private const int HeadLocFormat = 50;

    /// <summary>The offset of numGlyphs in 'maxp'.</summary>
    private const int MaxpGlyphCount = 4;

    /// <summary>The offset of the ascender in 'hhea'.</summary>
    private const int HheaAscender = 4;

    /// <summary>The offset of the descender in 'hhea'.</summary>
    private const int HheaDescender = 6;

    /// <summary>The offset of numberOfHMetrics in 'hhea'.</summary>
    private const int HheaMetricCount = 34;

    /// <summary>The offset of sTypoAscender in 'OS/2'.</summary>
    private const int Os2Ascender = 68;

    /// <summary>The offset of sTypoDescender in 'OS/2'.</summary>
    private const int Os2Descender = 70;

    /// <summary>The size of one long horizontal metric.</summary>
    private const int LongMetricSize = 4;

    /// <summary>The size of a long 'loca' entry.</summary>
    private const int LongLocaSize = 4;

    /// <summary>The bytes a short 'loca' entry is scaled by.</summary>
    private const int ShortLocaScale = 2;

    /// <summary>The deepest nesting of composite glyphs decoded.</summary>
    private const int MaxCompositeDepth = 8;

    /// <summary>The font data.</summary>
    private readonly ReadOnlyMemory<byte> _data;

    /// <summary>The face's table directory.</summary>
    private readonly SfntDirectory _directory;

    /// <summary>The 'loca' table.</summary>
    private readonly TableRange _loca;

    /// <summary>The 'glyf' table.</summary>
    private readonly TableRange _glyf;

    /// <summary>The 'hmtx' table.</summary>
    private readonly TableRange _hmtx;

    /// <summary>The number of long horizontal metrics.</summary>
    private readonly int _metricCount;

    /// <summary>Whether 'loca' holds 32-bit offsets.</summary>
    private readonly bool _longLoca;

    /// <summary>The chosen cmap subtables.</summary>
    private readonly CmapSelection _cmaps;

    /// <summary>The CFF outlines of an OpenType CFF font.</summary>
    private readonly CffProgram? _cff;

    /// <summary>Initializes a new instance of the <see cref="TrueTypeProgram"/> class.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="directory">The table directory.</param>
    private TrueTypeProgram(ReadOnlyMemory<byte> data, SfntDirectory directory)
    {
        _data = data;
        _directory = directory;
        var span = data.Span;
        var head = directory.Find(span, SfntDirectory.Head).Of(span);
        var unitsPerEm = FontBytes.U16(head, HeadUnitsPerEm);
        UnitsPerEm = unitsPerEm is >= MinUnitsPerEm and <= MaxUnitsPerEm ? unitsPerEm : DefaultUnitsPerEm;
        BoundingBox = new(FontBytes.S16(head, HeadXMin), FontBytes.S16(head, HeadYMin), FontBytes.S16(head, HeadXMax), FontBytes.S16(head, HeadYMax));
        _longLoca = FontBytes.S16(head, HeadLocFormat) == 1;
        _loca = directory.Find(span, SfntDirectory.Loca);
        _glyf = directory.Find(span, SfntDirectory.Glyf);
        _hmtx = directory.Find(span, SfntDirectory.Hmtx);
        var hhea = directory.Find(span, SfntDirectory.Hhea).Of(span);
        _metricCount = Math.Min(FontBytes.U16(hhea, HheaMetricCount), _hmtx.Length / LongMetricSize);
        (Ascent, Descent) = ReadVerticalMetrics(span, directory, hhea);
        var cffTable = directory.Find(span, SfntDirectory.Cff);
        if (_glyf.IsEmpty && !cffTable.IsEmpty && CffProgram.TryParse(data.Slice(cffTable.Offset, cffTable.Length), out var cff))
        {
            _cff = cff;
        }

        GlyphCount = CountGlyphs(span, directory);
        _cmaps = CmapSelection.Read(span, directory.Find(span, SfntDirectory.Cmap));
    }

    /// <summary>Gets the number of glyphs.</summary>
    internal int GlyphCount { get; }

    /// <summary>Gets the units of one em.</summary>
    internal float UnitsPerEm { get; }

    /// <summary>Gets the box every glyph fits in, in font units.</summary>
    internal FontBounds BoundingBox { get; }

    /// <summary>Gets the height above the baseline a line keeps clear, in font units.</summary>
    internal float Ascent { get; }

    /// <summary>Gets the depth below the baseline a line keeps clear, in font units; negative.</summary>
    internal float Descent { get; }

    /// <summary>Gets a value indicating whether outlines come from a CFF table.</summary>
    internal bool HasCffOutlines => _cff is not null;

    /// <summary>Parses a TrueType or OpenType font.</summary>
    /// <param name="data">The font data; the program keeps a reference to it.</param>
    /// <param name="program">The program.</param>
    /// <returns><see langword="true"/> when the data has an sfnt table directory.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParse(ReadOnlyMemory<byte> data, [NotNullWhen(true)] out TrueTypeProgram? program) => TryParse(data, 0, out program);

    /// <summary>Reads one face of a font or font collection.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="face">The face of a collection; 0 for a single font.</param>
    /// <param name="program">The face, when it could be read.</param>
    /// <returns><see langword="true"/> when the face was read.</returns>
    internal static bool TryParse(ReadOnlyMemory<byte> data, int face, [NotNullWhen(true)] out TrueTypeProgram? program)
    {
        program = SfntDirectory.TryRead(data.Span, face, out var directory) ? new TrueTypeProgram(data, directory) : null;
        return program is not null;
    }

    /// <summary>Gets the bytes of a table, as the shaper reads GSUB, GPOS, GDEF and kern.</summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table, or empty when the face has none.</returns>
    internal ReadOnlyMemory<byte> Table(uint tag)
    {
        var range = _directory.Find(_data.Span, tag);
        return range.IsEmpty ? ReadOnlyMemory<byte>.Empty : _data.Slice(range.Offset, range.Length);
    }

    /// <summary>Sends a glyph's outline to a sink, in font units with y up.</summary>
    /// <typeparam name="TSink">The sink's type.</typeparam>
    /// <param name="glyph">The glyph.</param>
    /// <param name="sink">The sink.</param>
    internal void DecodeGlyph<TSink>(int glyph, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        if (_cff is not null)
        {
            _cff.DecodeGlyph(glyph, ref sink);
            return;
        }

        DecodeGlyf(glyph, FontMatrix.Identity, 0, ref sink);
    }

    /// <summary>Finds the glyph of a Unicode code point.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph, or 0 for the missing glyph.</returns>
    internal int GetGlyphByUnicode(int codePoint)
    {
        var glyph = LookupUnicode(codePoint);
        return glyph >= 0 ? glyph : 0;
    }

    /// <summary>Gets how far a glyph moves the pen, in font units.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The advance.</returns>
    internal float GetAdvanceWidth(int glyph)
    {
        if (_metricCount == 0 || (uint)glyph >= (uint)GlyphCount)
        {
            return _cff?.GetAdvanceWidth(glyph) ?? 0;
        }

        var index = Math.Min(glyph, _metricCount - 1);
        return FontBytes.U16(_hmtx.Of(_data.Span), index * LongMetricSize);
    }

    /// <summary>Reads a component's offset and matrix. Point-matched components are placed without an offset.</summary>
    /// <param name="record">The composite record.</param>
    /// <param name="offset">The read position, after the flags and glyph index.</param>
    /// <param name="flags">The component flags.</param>
    /// <returns>The component transform.</returns>
    private static FontMatrix ReadComponentTransform(ReadOnlySpan<byte> record, ref int offset, int flags)
    {
        var xy = (flags & ArgsAreXYValues) != 0;
        float dx;
        float dy;
        if ((flags & ArgsAreWords) != 0)
        {
            dx = FontBytes.S16(record, offset);
            dy = FontBytes.S16(record, offset + FontBytes.U16Size);
            offset += FontBytes.U32Size;
        }
        else
        {
            dx = FontBytes.S8(record, offset);
            dy = FontBytes.S8(record, offset + 1);
            offset += FontBytes.U16Size;
        }

        var matrix = ReadComponentMatrix(record, ref offset, flags);
        if (!xy)
        {
            return matrix;
        }

        var scaled = (flags & ScaledOffset) != 0 && (flags & UnscaledOffset) == 0;
        return scaled
            ? matrix with { E = matrix.TransformX(dx, dy), F = matrix.TransformY(dx, dy) }
            : matrix with { E = dx, F = dy };
    }

    /// <summary>Reads a component's scale or 2x2 matrix.</summary>
    /// <param name="record">The composite record.</param>
    /// <param name="offset">The read position.</param>
    /// <param name="flags">The component flags.</param>
    /// <returns>The matrix without an offset.</returns>
    private static FontMatrix ReadComponentMatrix(ReadOnlySpan<byte> record, ref int offset, int flags)
    {
        FontMatrix matrix;
        if ((flags & HasScale) != 0)
        {
            matrix = FontMatrix.FromScale(FontBytes.F2Dot14(record, offset));
            offset += F2Dot14Size;
        }
        else if ((flags & HasXYScale) != 0)
        {
            matrix = new(FontBytes.F2Dot14(record, offset), 0, 0, FontBytes.F2Dot14(record, offset + F2Dot14Size), 0, 0);
            offset += XYScaleSize;
        }
        else if ((flags & HasTwoByTwo) != 0)
        {
            matrix = new(
                FontBytes.F2Dot14(record, offset),
                FontBytes.F2Dot14(record, offset + F2Dot14Size),
                FontBytes.F2Dot14(record, offset + (F2Dot14Size * ThirdValue)),
                FontBytes.F2Dot14(record, offset + (F2Dot14Size * FourthValue)),
                0,
                0);
            offset += TwoByTwoSize;
        }
        else
        {
            matrix = FontMatrix.Identity;
        }

        return matrix;
    }

    /// <summary>Reads the ascent and descent from 'hhea', falling back to 'OS/2' and then the bounding box.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="directory">The table directory.</param>
    /// <param name="hhea">The 'hhea' table.</param>
    /// <returns>The ascent and descent.</returns>
    private VerticalMetrics ReadVerticalMetrics(ReadOnlySpan<byte> data, SfntDirectory directory, ReadOnlySpan<byte> hhea)
    {
        var ascent = FontBytes.S16(hhea, HheaAscender);
        var descent = FontBytes.S16(hhea, HheaDescender);
        if (ascent == 0 && descent == 0)
        {
            var os2 = directory.Find(data, SfntDirectory.Os2).Of(data);
            ascent = FontBytes.S16(os2, Os2Ascender);
            descent = FontBytes.S16(os2, Os2Descender);
        }

        return ascent == 0 && descent == 0 ? new(BoundingBox.Top, BoundingBox.Bottom) : new(ascent, descent);
    }

    /// <summary>Counts the glyphs from 'maxp', falling back to 'loca' or the CFF table.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="directory">The table directory.</param>
    /// <returns>The glyph count.</returns>
    private int CountGlyphs(ReadOnlySpan<byte> data, SfntDirectory directory)
    {
        var maxp = directory.Find(data, SfntDirectory.Maxp).Of(data);
        var count = FontBytes.U16(maxp, MaxpGlyphCount);
        if (_cff is not null)
        {
            return count > 0 ? Math.Min(count, _cff.GlyphCount) : _cff.GlyphCount;
        }

        var locaEntries = (_loca.Length / (_longLoca ? LongLocaSize : FontBytes.U16Size)) - 1;
        return count > 0 ? Math.Min(count, Math.Max(locaEntries, 0)) : Math.Max(locaEntries, 0);
    }

    /// <summary>Looks up a code point in the Unicode cmaps.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph id, or -1.</returns>
    private int LookupUnicode(int codePoint)
    {
        var data = _data.Span;
        var glyph = TrueTypeCmap.Lookup(data, _cmaps.UnicodeFull, codePoint);
        if (glyph == 0)
        {
            glyph = TrueTypeCmap.Lookup(data, _cmaps.UnicodeBmp, codePoint);
        }

        return ToResult(glyph);
    }

    /// <summary>Turns a cmap result into a glyph id.</summary>
    /// <param name="glyph">The cmap result, zero for missing.</param>
    /// <returns>The glyph id, or -1.</returns>
    private int ToResult(int glyph) => glyph > 0 && glyph < GlyphCount ? glyph : -1;

    /// <summary>Gets a glyph's record from 'glyf'.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="glyph">The glyph id.</param>
    /// <returns>The record, or empty for an empty or invalid glyph.</returns>
    private ReadOnlySpan<byte> GetGlyphRecord(ReadOnlySpan<byte> data, int glyph)
    {
        if ((uint)glyph >= (uint)GlyphCount)
        {
            return [];
        }

        var loca = _loca.Of(data);
        long start;
        long end;
        if (_longLoca)
        {
            start = FontBytes.U32(loca, glyph * LongLocaSize);
            end = FontBytes.U32(loca, (glyph + 1) * LongLocaSize);
        }
        else
        {
            start = (long)FontBytes.U16(loca, glyph * FontBytes.U16Size) * ShortLocaScale;
            end = (long)FontBytes.U16(loca, (glyph + 1) * FontBytes.U16Size) * ShortLocaScale;
        }

        var length = end - start;
        return length >= GlyfOutline.HeaderSize && end <= _glyf.Length ? _glyf.Of(data).Slice((int)start, (int)length) : [];
    }

    /// <summary>Decodes a 'glyf' glyph, simple or composite.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="glyph">The glyph id.</param>
    /// <param name="transform">The transform to apply.</param>
    /// <param name="depth">The composite nesting depth.</param>
    /// <param name="sink">The sink.</param>
    private void DecodeGlyf<TSink>(int glyph, in FontMatrix transform, int depth, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var record = GetGlyphRecord(_data.Span, glyph);
        if (record.IsEmpty)
        {
            return;
        }

        var contours = FontBytes.S16(record, 0);
        if (contours >= 0)
        {
            GlyfOutline.DecodeSimple(record, contours, transform, ref sink);
        }
        else if (depth < MaxCompositeDepth)
        {
            DecodeComposite(record, transform, depth, ref sink);
        }
    }

    /// <summary>Decodes each component of a composite glyph with its transform.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="record">The composite record.</param>
    /// <param name="transform">The transform to apply.</param>
    /// <param name="depth">The composite nesting depth.</param>
    /// <param name="sink">The sink.</param>
    private void DecodeComposite<TSink>(ReadOnlySpan<byte> record, in FontMatrix transform, int depth, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var offset = GlyfOutline.HeaderSize;
        int flags;
        do
        {
            if (offset + ComponentHeader > record.Length)
            {
                return;
            }

            flags = FontBytes.U16(record, offset);
            var child = FontBytes.U16(record, offset + FontBytes.U16Size);
            offset += ComponentHeader;
            var local = ReadComponentTransform(record, ref offset, flags);
            DecodeGlyf(child, transform.Multiply(local), depth + 1, ref sink);
        }
        while ((flags & MoreComponents) != 0);
    }
}
