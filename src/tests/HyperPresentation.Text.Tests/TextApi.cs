// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>The text library's public API as the test generator writes it: a call of every member, and what is left to other tests.</summary>
[FuzzPublicApi(typeof(TextStyle))]
[FuzzBuildFrom(typeof(LayoutRect))]
[FuzzValuesFrom(typeof(ImagePathValues))]
[FuzzSuppliedElsewhere(typeof(FontFace))]
[FuzzSuppliedElsewhere(typeof(ShapingFont))]
[FuzzSuppliedElsewhere(typeof(TrueTypeProgram))]
[FuzzSuppliedElsewhere(typeof(ShapingContext))]
[FuzzSuppliedElsewhere(typeof(Microsoft.Win32.SafeHandles.SafeFileHandle))]
[FuzzedElsewhere(typeof(FontFace), $"Read only from a font file. {FontTest}")]
[FuzzedElsewhere(typeof(FontFormatException), "An exception with the standard constructors only, which the font readers throw; FontFaceFuzzTests checks none escapes a face.")]
[FuzzedElsewhere(typeof(FontTextPainter), RunsTest)]
[FuzzedElsewhere(typeof(TextRun), $"The data a run is, holding a surface. {RunsTest}")]
[FuzzedElsewhere(typeof(TextRuns), RunsTest)]
[FuzzedElsewhere(typeof(TrueTypeProgram), $"Read only from a font's tables. {FontTest} TrueTypeProgramTests checks each table it reads.")]
[FuzzedElsewhere(typeof(CffProgram), $"Read only from a font's CFF table. {FontTest} CffProgramTests checks the glyphs it draws.")]
[FuzzedElsewhere(typeof(PlacedGlyph), $"The data a shaped glyph is, holding its face. {FontTest}")]
[FuzzedElsewhere(typeof(ShapingFont), $"Made only from a font's program. {FontTest}")]
[FuzzedElsewhere(typeof(OpenTypeShaper), $"Made only from a font. {FontTest} The script shaping tests check its output for every script.")]
[FuzzedElsewhere(typeof(ShapingContext), $"The data a shaping step reads, holding a font. {FontTest}")]
[FuzzedElsewhere(typeof(GlyphBuffer), $"Owns rented glyph records. {FontTest} ShapingBuffersTests checks it grows, keeps and gives back its records.")]
[FuzzExplained("GlyfOutline.DecodeSimple", $"Generic over the outline sink. {FontTest} GlyfOutlineTests checks the outlines it decodes.")]
[FuzzExplained("Type2Interpreter.Run", $"Generic over the outline sink. {FontTest} Type2InterpreterTests checks every charstring operator.")]
[FuzzExplained("SequenceContext.MatchBacktrack", $"Generic over the matcher. {FontTest}")]
[FuzzExplained("SequenceContext.MatchLookahead", $"Generic over the matcher. {FontTest}")]
internal static partial class TextApi
{
    /// <summary>Why the text runs are left to their own test.</summary>
    private const string RunsTest = "Owns the surfaces it draws text into; TextRunsFuzzTests lays out, measures and draws any text in any style through it.";

    /// <summary>Why the font engine's parts are left to the font test.</summary>
    private const string FontTest = "FontFaceFuzzTests opens every bundled and built font with bytes damaged, and measures, shapes and draws any text with each face.";
}
