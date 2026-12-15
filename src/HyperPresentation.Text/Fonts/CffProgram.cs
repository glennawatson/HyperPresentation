// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace HyperPresentation.Text.Fonts;

/// <summary>
/// A Compact Font Format program: a bare FontFile3 (Type1C or CIDFontType0C) or the 'CFF ' table of an OpenType font.
/// Outlines run through a Type 2 charstring interpreter. Damaged data gives empty outlines rather than errors.
/// </summary>
[DebuggerDisplay("CffProgram: {GlyphCount} glyphs")]
public sealed class CffProgram
{
    /// <summary>The CFF major version this reader supports.</summary>
    private const int SupportedMajor = 1;

    /// <summary>The offset of the header size in the header.</summary>
    private const int HeaderSizeOffset = 2;

    /// <summary>The smallest valid header.</summary>
    private const int MinHeaderSize = 4;

    /// <summary>The largest number of Font DICTs read from an FDArray.</summary>
    private const int MaxFontDicts = 256;

    /// <summary>The smallest em a font has.</summary>
    private const int MinUnitsPerEm = 16;

    /// <summary>The largest em a font has.</summary>
    private const int MaxUnitsPerEm = 16_384;

    /// <summary>The font data.</summary>
    private readonly ReadOnlyMemory<byte> _data;

    /// <summary>The CharStrings INDEX.</summary>
    private readonly CffIndex _charStrings;

    /// <summary>The Global Subr INDEX.</summary>
    private readonly CffIndex _globalSubrs;

    /// <summary>The Private DICT of each Font DICT; one entry for a font that is not CID-keyed.</summary>
    private readonly CffPrivate[] _privates;

    /// <summary>The Font DICT of each glyph, for CID-keyed fonts.</summary>
    private readonly byte[]? _fontDictSelect;

    /// <summary>Initializes a new instance of the <see cref="CffProgram"/> class.</summary>
    /// <param name="data">The font data.</param>
    /// <param name="top">The Top DICT.</param>
    /// <param name="indexes">The CharStrings, String and Global Subr INDEXes.</param>
    private CffProgram(ReadOnlyMemory<byte> data, in CffTopDict top, in CffIndexes indexes)
    {
        _data = data;
        var span = data.Span;
        (_charStrings, _, _globalSubrs) = indexes;
        GlyphCount = _charStrings.Count;
        IsCidKeyed = top.IsCid;
        BoundingBox = top.BoundingBox;
        var matrix = top.Matrix ?? FontMatrix.Default;
        if (top.IsCid)
        {
            (_privates, var fontMatrix) = ReadFontDicts(span, top.FdArray);
            matrix = fontMatrix is { } inner && top.Matrix is { } outer ? inner.Multiply(outer) : fontMatrix ?? matrix;
            _fontDictSelect = CffFdSelect.Read(span, top.FdSelect, GlyphCount, _privates.Length);
        }
        else
        {
            _privates = [CffPrivate.Read(span, top.PrivateSize, top.PrivateOffset)];
        }

        FontMatrix = matrix;
    }

    /// <summary>Gets the number of glyphs.</summary>
    public int GlyphCount { get; }

    /// <summary>Gets the matrix from glyph units to the em square.</summary>
    public FontMatrix FontMatrix { get; }

    /// <summary>Gets the units of one em.</summary>
    public float UnitsPerEm
    {
        get
        {
            // A matrix that gives an em no font has, such as none at all, would turn sizes into infinities, so it is ignored.
            var units = MathF.Round(1 / FontMatrix.A);
            return units is >= MinUnitsPerEm and <= MaxUnitsPerEm ? units : MathF.Round(1 / FontMatrix.Default.A);
        }
    }

    /// <summary>Gets the box every glyph fits in, in font units.</summary>
    public FontBounds BoundingBox { get; }

    /// <summary>Gets a value indicating whether the font is CID-keyed.</summary>
    public bool IsCidKeyed { get; }

    /// <summary>Parses a CFF font.</summary>
    /// <param name="data">The CFF data; the program keeps a reference to it.</param>
    /// <param name="program">The program.</param>
    /// <returns><see langword="true"/> when the data is a CFF version 1 font with charstrings.</returns>
    public static bool TryParse(ReadOnlyMemory<byte> data, [NotNullWhen(true)] out CffProgram? program)
    {
        program = null;
        var span = data.Span;
        if (span.Length < MinHeaderSize || span[0] != SupportedMajor)
        {
            return false;
        }

        _ = CffIndex.Read(span, span[HeaderSizeOffset], out var position);
        var topDicts = CffIndex.Read(span, position, out position);
        var strings = CffIndex.Read(span, position, out position);
        var globalSubrs = CffIndex.Read(span, position, out _);
        var top = CffTopDict.Read(topDicts.Get(span, 0));
        var charStrings = top.CharStrings > 0 ? CffIndex.Read(span, top.CharStrings, out _) : default;
        if (charStrings.Count == 0)
        {
            return false;
        }

        program = new(data, top, new CffIndexes(charStrings, strings, globalSubrs));
        return true;
    }

    /// <summary>Sends a glyph's outline to a sink, in font units with y up.</summary>
    /// <typeparam name="TSink">The sink's type.</typeparam>
    /// <param name="glyph">The glyph.</param>
    /// <param name="sink">The sink.</param>
    public void DecodeGlyph<TSink>(int glyph, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        // The seac accent composition of old Type 1 style charstrings needs glyph names, which OpenType fonts never use.
        _ = RunCharstring(glyph, 0, 0, false, ref sink);
    }

    /// <summary>Gets a glyph's width from its charstring, or the default width when it gives none.</summary>
    /// <param name="glyph">The glyph id.</param>
    /// <returns>The width in font units.</returns>
    public float GetAdvanceWidth(int glyph)
    {
        var sink = default(NullOutlineSink);
        return RunCharstring(glyph, 0, 0, true, ref sink).Width;
    }

    /// <summary>Reads the Font DICTs of a CID-keyed font.</summary>
    /// <param name="data">The CFF data.</param>
    /// <param name="fontDictArray">The offset of the FDArray INDEX.</param>
    /// <returns>The Private DICT of each Font DICT, and the first Font DICT's matrix.</returns>
    private static CffFontDicts ReadFontDicts(ReadOnlySpan<byte> data, int fontDictArray)
    {
        var index = fontDictArray > 0 ? CffIndex.Read(data, fontDictArray, out _) : default;
        var count = Math.Clamp(index.Count, 1, MaxFontDicts);
        var privates = new CffPrivate[count];
        FontMatrix? matrix = null;
        for (var i = 0; i < count; i++)
        {
            var fontDict = CffTopDict.Read(index.Get(data, i));
            privates[i] = CffPrivate.Read(data, fontDict.PrivateSize, fontDict.PrivateOffset);
            matrix ??= fontDict.Matrix;
        }

        return new(privates, matrix);
    }

    /// <summary>Gets the Private DICT values that apply to a glyph.</summary>
    /// <param name="glyph">The glyph id.</param>
    /// <returns>The values.</returns>
    private CffPrivate GetPrivate(int glyph)
    {
        // Only a glyph with a charstring gets here, and the selection has a place for every one of those.
        var dict = _fontDictSelect is null ? 0 : _fontDictSelect[glyph];
        return _privates[dict];
    }

    /// <summary>Runs a glyph's charstring.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="glyph">The glyph id.</param>
    /// <param name="x">The starting x.</param>
    /// <param name="y">The starting y.</param>
    /// <param name="widthOnly">Whether to stop once the width is known.</param>
    /// <param name="sink">The sink.</param>
    /// <returns>The width and any accented-character request; empty for an unknown glyph.</returns>
    private CharstringOutcome RunCharstring<TSink>(int glyph, float x, float y, bool widthOnly, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var span = _data.Span;
        var charstring = _charStrings.Get(span, glyph);
        if (charstring.IsEmpty)
        {
            return default;
        }

        // The scratch is pooled rather than stack allocated: a sink may be a ref struct, and the compiler cannot prove
        // that stack memory held by the interpreter would not escape into it.
        var scratch = ArrayPool<float>.Shared.Rent(CharstringLimits.ScratchSize);
        try
        {
            var interpreter = new Type2Interpreter(span, _globalSubrs, GetPrivate(glyph), widthOnly, scratch);
            interpreter.Run(charstring, x, y, ref sink);
            return interpreter.Outcome;
        }
        finally
        {
            ArrayPool<float>.Shared.Return(scratch);
        }
    }
}
