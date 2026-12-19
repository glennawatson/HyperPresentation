// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;

namespace HyperPresentation.Text.Shaping;

/// <summary>
/// A shaper that reads the font's own OpenType layout tables (OpenType specification: GSUB, GPOS and
/// GDEF) and applies them to text. It selects the script and language system, applies glyph substitution (single, multiple,
/// alternate, ligature, contextual, chaining contextual and reverse chaining lookups) and glyph positioning (single, pair,
/// cursive, mark-to-base, mark-to-ligature, mark-to-mark and contextual lookups), joins Arabic letters, forms and reorders
/// Indic syllables, and puts mixed-direction text in visual order (Unicode Standard Annex #9). Members are safe to call from
/// several threads.
/// </summary>
/// <remarks>
/// Scripts that need their own shaping model are Arabic, the Indic scripts, Khmer, Myanmar, and Sinhala, Tibetan and Mongolian,
/// which follow the Universal Shaping Engine model; other scripts use the default features, with mark positioning, which covers
/// Latin, Greek, Cyrillic, Hebrew, Thai and Han. Khmer puts the subscript ro and the vowel signs written before the base in
/// front of it, Myanmar orders each syllable by position so the kinzi, medials and vowel signs fall where the font expects,
/// Sinhala moves its vowel signs written before the consonant and splits the ones that wrap it, and Mongolian joins its
/// letters into initial, medial and final forms. Hangul jamo join into the syllable's own character when the font has it, and
/// the Thai and Lao vowel sign "am" splits when the font lacks it.
/// </remarks>
[DebuggerDisplay("OpenTypeShaper")]
public sealed class OpenTypeShaper
{
    /// <summary>The font.</summary>
    private readonly ShapingFont _source;

    /// <summary>The font's layout tables.</summary>
    private readonly OtFontLayout _layout;

    /// <summary>The reusable glyph buffer and layout engines for this font.</summary>
    private ShapingSession? _spare;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeShaper"/> class.</summary>
    /// <param name="source">The font to take glyphs, metrics and layout tables from.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public OpenTypeShaper(ShapingFont source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        _layout = new(source);
    }

    /// <summary>Shapes text into positioned glyphs in visual order.</summary>
    /// <param name="text">The text.</param>
    /// <param name="options">The direction, script, language and features.</param>
    /// <param name="output">Receives the glyphs.</param>
    /// <returns><see langword="true"/> when the text's base direction is right to left.</returns>
    public bool Shape(ReadOnlySpan<char> text, ShapingOptions options, List<ShapedGlyph> output)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(output);
        if (text.IsEmpty)
        {
            return false;
        }

        var session = ShapingSession.Rent(ref _spare);
        var vertical = options.WritingMode == WritingMode.Vertical;
        var codePoints = ArrayPool<int>.Shared.Rent(text.Length);
        var clusters = ArrayPool<int>.Shared.Rent(text.Length);
        var levels = ArrayPool<byte>.Shared.Rent(text.Length);
        var scripts = ArrayPool<ShapingScript>.Shared.Rent(text.Length);
        try
        {
            var count = TextRunOrder.Decode(text, codePoints, clusters);
            var baseLevel = vertical ? Bidi.LeftToRight : TextRunOrder.BaseLevel(options.Direction, codePoints.AsSpan(0, count));
            levels.AsSpan(0, count).Clear();
            if (!vertical)
            {
                Bidi.ResolveLevels(codePoints.AsSpan(0, count), baseLevel, levels.AsSpan(0, count));
            }

            TextRunOrder.ResolveScripts(codePoints.AsSpan(0, count), options.Script, scripts.AsSpan(0, count));
            ShapeSegments(session, new(codePoints, clusters, levels, scripts, count), options, vertical, output);
            return baseLevel == Bidi.RightToLeft;
        }
        finally
        {
            ArrayPool<int>.Shared.Return(codePoints);
            ArrayPool<int>.Shared.Return(clusters);
            ArrayPool<byte>.Shared.Return(levels);
            ArrayPool<ShapingScript>.Shared.Return(scripts, true);
            session.Return(ref _spare);
        }
    }

    /// <summary>Shapes each run of one script and level and puts the runs in visual order.</summary>
    /// <param name="session">The shaping work space retained by this font.</param>
    /// <param name="text">The characters, with their clusters, levels and scripts.</param>
    /// <param name="options">The shaping options.</param>
    /// <param name="vertical">Whether the text is written vertically.</param>
    /// <param name="output">Receives the glyphs.</param>
    private void ShapeSegments(ShapingSession session, in RunText text, ShapingOptions options, bool vertical, List<ShapedGlyph> output)
    {
        var first = output.Count;
        var language = OtLanguages.TagFor(options.Language);
        var segments = ArrayPool<RunSpan>.Shared.Rent(text.Count);
        try
        {
            var segmentCount = 0;
            var start = 0;
            while (start < text.Count)
            {
                var end = start + 1;
                while (end < text.Count && text.Levels[end] == text.Levels[start] && ReferenceEquals(text.Scripts[end], text.Scripts[start]))
                {
                    end++;
                }

                var before = output.Count;
                var kind = new SegmentKind(text.Scripts[start], (text.Levels[start] & 1) != 0, vertical);
                var plan = _layout.PlanFor(kind.Script, language, kind.RightToLeft, vertical, options.Features);
                SegmentShaper.Shape(session, new(_source, _layout), plan, kind, text.CodePoints.AsSpan(start, end - start), text.Clusters.AsSpan(start, end - start), output);
                segments[segmentCount] = new(before, output.Count - before, text.Levels[start]);
                segmentCount++;
                start = end;
            }

            TextRunOrder.Reorder(output, first, segments.AsSpan(0, segmentCount));
        }
        finally
        {
            ArrayPool<RunSpan>.Shared.Return(segments);
        }
    }

    /// <summary>The characters of a text with what is known about each.</summary>
    /// <param name="CodePoints">The characters.</param>
    /// <param name="Clusters">The UTF-16 index of each character.</param>
    /// <param name="Levels">The embedding level of each character.</param>
    /// <param name="Scripts">The script of each character.</param>
    /// <param name="Count">The number of characters.</param>
    private readonly record struct RunText(int[] CodePoints, int[] Clusters, byte[] Levels, ShapingScript[] Scripts, int Count);
}
