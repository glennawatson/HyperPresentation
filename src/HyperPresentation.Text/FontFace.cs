// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using HyperCodecs.Imaging;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text;

/// <summary>
/// One face of a TrueType or OpenType font, read from its bytes: which characters it has, how wide they are, and their
/// outlines added to a path in pixels. The glyphs of the first few hundred characters, which nearly all interface text
/// uses, are kept once looked up, so measuring a label is a table read per character.
/// </summary>
/// <remarks>
/// The tables of a font are read as they are first needed, and fallback fonts come from the system's font folders, so a damaged
/// table can surface long after the face opened. Every read here treats a damaged table as a font without that part: a character it
/// cannot look up is missing, a glyph whose width it cannot read takes no room, text it cannot shape is laid out one glyph per
/// character, and an outline it cannot read draws what it read before the damage.
/// </remarks>
[DebuggerDisplay("FontFace: {Program.GlyphCount} glyphs")]
public sealed class FontFace
{
    /// <summary>The characters whose glyph is kept once looked up: Latin, Latin-1 and Latin Extended-A and -B.</summary>
    private const int KeptCharacters = 0x250;

    /// <summary>A kept slot not looked up yet.</summary>
    private const int Unknown = int.MinValue;

    /// <summary>The kept glyph of each common character.</summary>
    private readonly int[] _glyphs = CreateGlyphSlots();

    /// <summary>The shaper of the face, made the first time text needs shaping.</summary>
    private OpenTypeShaper? _shaper;

    /// <summary>1 once shaping has met a damaged layout table, after which text is laid out one glyph per character.</summary>
    private int _unshaped;

    /// <summary>Initializes a new instance of the <see cref="FontFace"/> class.</summary>
    /// <param name="program">The font program.</param>
    private FontFace(TrueTypeProgram program) => Program = program;

    /// <summary>Gets the font program.</summary>
    internal TrueTypeProgram Program { get; }

    /// <summary>Gets the number of faces in font data: the faces of a collection, or 1 for a single font.</summary>
    /// <param name="font">The font file's bytes.</param>
    /// <returns>The number of faces.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int FaceCount(ReadOnlySpan<byte> font) => SfntDirectory.FaceCount(font);

    /// <summary>Reads a face of a font file.</summary>
    /// <param name="font">The font file's bytes; the face keeps them.</param>
    /// <param name="face">The face of a collection; 0 for a single font.</param>
    /// <returns>The face, or <see langword="null"/> when the bytes are not a TrueType or OpenType font with that face.</returns>
    public static FontFace? Open(byte[] font, int face)
    {
        ArgumentNullException.ThrowIfNull(font);
        try
        {
            return TrueTypeProgram.TryParse(font, face, out var program) ? new FontFace(program) : null;
        }
        catch (FontFormatException)
        {
            return null;
        }
    }

    /// <summary>Gets how far the face rises above the baseline at a size.</summary>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The ascent in pixels.</returns>
    public float Ascent(float size) => Program.Ascent * size / Program.UnitsPerEm;

    /// <summary>Gets how far the face hangs below the baseline at a size.</summary>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The descent in pixels, positive.</returns>
    public float Descent(float size) => MathF.Abs(Program.Descent) * size / Program.UnitsPerEm;

    /// <summary>Gets whether the face has a glyph for a character.</summary>
    /// <param name="rune">The character.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Has(Rune rune) => Lookup(rune) > 0;

    /// <summary>Gets whether the face has a glyph for every character of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    public bool HasAll(ReadOnlySpan<char> text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Has(rune))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Measures a text in this face alone.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The width in pixels.</returns>
    public float Measure(ReadOnlySpan<char> text, float size)
    {
        var units = 0F;
        foreach (var rune in text.EnumerateRunes())
        {
            units += AdvanceUnits(GlyphOf(rune));
        }

        return units * size / Program.UnitsPerEm;
    }

    /// <summary>Shapes a text with the face's OpenType layout tables: joining, reordering, ligatures, marks and kerning.</summary>
    /// <param name="text">The text, all in this face.</param>
    /// <param name="glyphs">Receives the glyphs in visual order, with advances and offsets as shares of an em.</param>
    internal void Shape(ReadOnlySpan<char> text, List<ShapedGlyph> glyphs)
    {
        if (Volatile.Read(ref _unshaped) == 0)
        {
            try
            {
                _ = (_shaper ??= new(new ShapingFont(Program))).Shape(text, ShapingOptions.Default, glyphs);
                return;
            }
            catch (FontFormatException)
            {
                Volatile.Write(ref _unshaped, 1);
            }
        }

        Unshaped(text, glyphs);
    }

    /// <summary>Gets how far a glyph moves the pen.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <returns>The advance in pixels.</returns>
    internal float Advance(int glyph, float size) => AdvanceUnits(glyph) * size / Program.UnitsPerEm;

    /// <summary>Gets the glyph of a code point from the character map, or none when the map is damaged.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph, or 0 or less when the face has none.</returns>
    internal int GlyphOfCodePoint(int codePoint)
    {
        try
        {
            return Program.GetGlyphByUnicode(codePoint);
        }
        catch (FontFormatException)
        {
            return 0;
        }
    }

    /// <summary>Gets the glyph of a character, or the missing glyph.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The glyph.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int GlyphOf(Rune rune) => Math.Max(Lookup(rune), 0);

    /// <summary>Draws a text in this face alone into a path.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <param name="origin">Where the text starts on its baseline.</param>
    /// <param name="outlines">The path the outlines are added to, in pixels.</param>
    internal void Draw(ReadOnlySpan<char> text, float size, TextOrigin origin, ImagePath outlines)
    {
        var x = origin.X;
        foreach (var rune in text.EnumerateRunes())
        {
            var glyph = GlyphOf(rune);
            DrawGlyph(glyph, size, new(x, origin.Baseline), outlines);
            x += Advance(glyph, size);
        }
    }

    /// <summary>Draws one glyph into a path.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <param name="size">The size in pixels per em.</param>
    /// <param name="origin">Where the glyph's origin goes on the baseline.</param>
    /// <param name="outlines">The path the outlines are added to, in pixels.</param>
    internal void DrawGlyph(int glyph, float size, TextOrigin origin, ImagePath outlines)
    {
        var pen = new OutlinePen(outlines, size / Program.UnitsPerEm, origin.X, origin.Baseline);
        try
        {
            Program.DecodeGlyph(glyph, ref pen);
        }
        catch (FontFormatException)
        {
            // A damaged outline keeps what was read before the damage, closed like any other.
        }

        pen.Close();
    }

    /// <summary>Makes the kept glyph slots, none looked up yet.</summary>
    /// <returns>The slots.</returns>
    private static int[] CreateGlyphSlots()
    {
        var slots = new int[KeptCharacters];
        Array.Fill(slots, Unknown);
        return slots;
    }

    /// <summary>Looks a character's glyph up, from the kept slots for common characters.</summary>
    /// <param name="rune">The character.</param>
    /// <returns>The glyph, or 0 or less when the face has none.</returns>
    private int Lookup(Rune rune)
    {
        var value = rune.Value;
        if ((uint)value >= KeptCharacters)
        {
            return GlyphOfCodePoint(value);
        }

        // Two threads that look up the same character store the same glyph, so a race only repeats the search.
        ref var slot = ref _glyphs[value];
        var glyph = Volatile.Read(ref slot);
        if (glyph == Unknown)
        {
            glyph = GlyphOfCodePoint(value);
            Volatile.Write(ref slot, glyph);
        }

        return glyph;
    }

    /// <summary>Gets how far a glyph moves the pen in font units, or nothing when the metrics are damaged.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The advance in font units.</returns>
    private float AdvanceUnits(int glyph)
    {
        try
        {
            return Program.GetAdvanceWidth(glyph);
        }
        catch (FontFormatException)
        {
            return 0;
        }
    }

    /// <summary>Lays a text out one glyph per character, in the order of the text, for a face whose layout tables are damaged.</summary>
    /// <param name="text">The text.</param>
    /// <param name="glyphs">Receives the glyphs, with advances as shares of an em.</param>
    private void Unshaped(ReadOnlySpan<char> text, List<ShapedGlyph> glyphs)
    {
        glyphs.Clear();
        var cluster = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var glyph = GlyphOf(rune);
            glyphs.Add(new(glyph, cluster, AdvanceUnits(glyph) / Program.UnitsPerEm, 0, 0));
            cluster += rune.Utf16SequenceLength;
        }
    }
}
