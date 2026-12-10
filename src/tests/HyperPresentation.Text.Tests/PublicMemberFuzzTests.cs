// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Calls every public static method of the text library's helper classes, and every public member of its values, with any arguments,
/// and checks each one returns or refuses an argument outside its contract. It also checks every public member and type is fuzzed,
/// here or by the test each entry names.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Why the rasterizer's members are left to their own test.</summary>
    private const string RasterizerTest = "Takes edges as a span, which reflection cannot pass; OutlineRasterizerFuzzTests rasterises any edges into any mask.";

    /// <summary>Why the text runs are left to their own test.</summary>
    private const string RunsTest = "Owns the surfaces it draws text into; TextRunsFuzzTests lays out, measures and draws any text in any style through it.";

    /// <summary>Gets the library and how to fuzz it.</summary>
    private static PublicApiSetup Setup { get; } = new(
        typeof(TextStyle).Assembly,
        [typeof(TextStyle).Assembly],
        static (_, _) => null,
        static _ => false,
        [],
        new Dictionary<string, string>(StringComparer.Ordinal) { ["OutlineRasterizer.WriteMask"] = RasterizerTest, ["OutlineRasterizer.WriteSurface"] = RasterizerTest },
        new Dictionary<Type, string>
        {
            [typeof(FontFace)] = "Read only from a font file; FontFaceFuzzTests opens damaged fonts and measures, shapes and draws any text with every face read.",
            [typeof(FontFormatException)] = "An exception with the standard constructors only, which the font readers throw; FontFaceFuzzTests checks none escapes a face.",
            [typeof(FontTextPainter)] = RunsTest,
            [typeof(TextRun)] = $"The data a run is, holding a surface. {RunsTest}",
            [typeof(TextRuns)] = RunsTest,
        },
        static () => new PlainScope());

    /// <summary>Gets what the library offers to fuzz.</summary>
    private static PublicApiCatalogue Catalogue { get; } = PublicApiFuzz.Catalogue(Setup);

    /// <summary>Verifies that any member called on any value with any arguments returns or refuses the arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyCall_ReturnsOrRefuses()
    {
        var checkedCases = 0;
        PublicApiFuzz.Calls(Setup, Catalogue).Sample(
            call =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                PublicApiFuzz.Run(Setup, call);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every member and type is fuzzed here or by a test its entry names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMemberAndType_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PublicApiFuzz.Unfuzzed(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.Stale(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.UnfuzzedTypes(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.StaleTypes(Setup, Catalogue)).IsEmpty();
        }
    }
}
