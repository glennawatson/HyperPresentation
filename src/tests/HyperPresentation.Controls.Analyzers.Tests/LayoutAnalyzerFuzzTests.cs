// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>
/// Checks the layout analyzer on its own. It is fed layouts that are cut short, have a character changed, or name an element or a member that is not
/// there; it must never fail, and it reports only the rules it declares, at places inside the layout.
/// </summary>
public sealed class LayoutAnalyzerFuzzTests
{
    /// <summary>The id the compiler reports when an analyzer throws.</summary>
    private const string AnalyzerFailed = "AD0001";

    /// <summary>The roots the layouts are made of, some of which are not elements or have members that are not properties.</summary>
    private static readonly string[] Roots =
    [
        "{ \"type\": \"Column\" }",
        "{ \"type\": \"Label\", \"text\": { \"bind\": \"Title\" } }",
        "{ \"type\": \"Label\", \"text\": { \"bind\": \"Missing\" } }",
        "{ \"type\": \"Nope\" }",
        "{ \"type\": \"Column\", \"nope\": 1, \"children\": [ { \"type\": \"Button\", \"text\": 5 } ] }",
        "{ \"type\": \"Button\", \"text\": \"Save\", \"click\": \"Save\" }",
    ];

    /// <summary>Verifies the rules it declares, which take no input to fuzz: they are distinct and each has an id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SupportedDiagnostics_AreDistinctRulesWithAnId()
    {
        var rules = new LayoutAnalyzer().SupportedDiagnostics;

        await Assert.That(rules.Select(static rule => rule.Id).Distinct().Count()).IsEqualTo(rules.Length);
        await Assert.That(rules.Any(static rule => rule.Id.Length == 0)).IsFalse();
    }

    /// <summary>Fuzzes the analysis: any damaged layout is analysed without a failure, and what is reported is a rule the analyzer declares, at a place in the layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Analyze_AnyDamagedLayout_ReportsOnlyItsRulesInsideTheText()
    {
        var rules = new LayoutAnalyzer().SupportedDiagnostics.Select(static rule => rule.Id).ToHashSet(StringComparer.Ordinal);
        var ran = 0;
        await Gen.Select(Gen.Int[0, Roots.Length - 1], Gen.Int[0, 1_000], Gen.Bool, Gen.Char).SampleAsync(
            async (root, cut, replace, letter) =>
            {
                _ = Interlocked.Increment(ref ran);
                var layout = GeneratorRun.Layout(Roots[root]);
                var at = cut % (layout.Length + 1);
                var text = replace && at < layout.Length ? $"{layout[..at]}{letter}{layout[(at + 1)..]}" : layout[..at];
                var compilation = GeneratorRun.Compile(GeneratorRun.Model);
                ImmutableArray<AdditionalText> files = [new LayoutText(GeneratorRun.LayoutPath, text)];
                var found = await compilation.WithAnalyzers([new LayoutAnalyzer()], new AnalyzerOptions(files)).GetAnalyzerDiagnosticsAsync();
                return found.All(problem => problem.Id != AnalyzerFailed && rules.Contains(problem.Id) && problem.Location.SourceSpan.End <= text.Length);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(ran).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
