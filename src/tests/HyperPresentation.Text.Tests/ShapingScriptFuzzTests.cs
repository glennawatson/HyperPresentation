// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives shaping scripts any name, kind and tags.</summary>
public sealed class ShapingScriptFuzzTests
{
    /// <summary>Verifies a script keeps its name, kind and the very array of tags, and only the shared common script is common, even when a copy has its parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndOnlyTheSharedScriptIsCommon()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, Gen.Enum<ShapingKind>(), FuzzNumbers.Mask.Array[0, FuzzValues.ListLength]).Sample(
            (name, kind, tags) =>
            {
                _ = cases.Add();
                var script = new ShapingScript(name, kind, tags);
                var copyOfCommon = ShapingScript.Common with { };
                var (deconstructedName, deconstructedKind, deconstructedTags) = script;
                return script.Name.AsSpan().SequenceEqual(name) && script.Kind == kind && ReferenceEquals(script.Tags, tags)
                    && deconstructedName.AsSpan().SequenceEqual(name) && deconstructedKind == kind && ReferenceEquals(deconstructedTags, tags)
                    && !script.IsCommon && ShapingScript.Common.IsCommon && !copyOfCommon.IsCommon && copyOfCommon == ShapingScript.Common
                    && script == script with { } && script != script with { Kind = kind == ShapingKind.Default ? ShapingKind.Arabic : ShapingKind.Default };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
