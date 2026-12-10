// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>
/// Calls every public static method of the core library's helper classes, and every public member of its values, with any arguments,
/// and checks each one returns or refuses an argument outside its contract. It also checks every public member and type is fuzzed.
/// </summary>
public sealed class PublicMemberFuzzTests
{
    /// <summary>Why the text navigation helpers are left to their own test.</summary>
    private const string TextNavigationTest =
        "Takes the text as a span, which reflection cannot pass; TextNavigationFuzzTests checks it over any text against the spans tiling the text.";

    /// <summary>Gets the library and how to fuzz it.</summary>
    private static PublicApiSetup Setup { get; } = new(
        typeof(LayoutRect).Assembly,
        [typeof(LayoutRect).Assembly],
        static (_, _) => null,
        static _ => false,
        [],
        Explained,
        FuzzedElsewhere,
        static () => new PlainScope());

    /// <summary>Gets what the library offers to fuzz.</summary>
    private static PublicApiCatalogue Catalogue { get; } = PublicApiFuzz.Catalogue(Setup);

    /// <summary>Gets the members left to their own tests, each with the test that fuzzes it instead.</summary>
    private static Dictionary<string, string> Explained => new(StringComparer.Ordinal)
    {
        ["LazySequence.Concat"] = "Generic over the signal's values; LazySequenceFuzzTests checks it against a list model.",
        ["NativeLibraries.Register"] = "Installs a resolver on an assembly once for the whole process; NativeLibrariesTests covers both its outcomes.",
        ["NativeLibraries.TryLoad"] =
            "Loads native libraries by name into the test process, which random names could do with any library on the machine; "
            + "NativeLibrariesTests fuzzes it with lists of real and missing names.",
        ["TextBoundaries.After"] = TextNavigationTest,
        ["TextBoundaries.At"] = TextNavigationTest,
        ["TextBoundaries.Before"] = TextNavigationTest,
        ["TextRanges.Expand"] = TextNavigationTest,
        ["TextRanges.Move"] = TextNavigationTest,
        ["TextRanges.MoveEndpoint"] = TextNavigationTest,
    };

    /// <summary>Gets the public types other tests fuzz, each with the test that does and how.</summary>
    private static Dictionary<Type, string> FuzzedElsewhere => new()
    {
        [typeof(Rendering.RenderTarget)] = "Wraps a span of pixels, which reflection cannot pass; RenderTargetFuzzTests checks its size rules over any sizes and strides.",
    };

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

    /// <summary>Verifies that every member is fuzzed here or by a test its entry names, so none is left out by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMember_IsFuzzed()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PublicApiFuzz.Unfuzzed(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.Stale(Setup, Catalogue)).IsEmpty();
        }
    }

    /// <summary>Verifies that every public type is fuzzed here, by the test its entry names, or has no code of its own to fuzz.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPublicType_IsFuzzedOrHasNoCode()
    {
        using (Assert.Multiple())
        {
            await Assert.That(PublicApiFuzz.UnfuzzedTypes(Setup, Catalogue)).IsEmpty();
            await Assert.That(PublicApiFuzz.StaleTypes(Setup, Catalogue)).IsEmpty();
        }
    }
}
