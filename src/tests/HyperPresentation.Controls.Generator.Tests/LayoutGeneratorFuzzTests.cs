// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the layout generator on its own. It is fed layouts that are cut short, have a character changed, or name elements and members that are
/// not there; it must never fail, and every file it writes must be C# that parses.
/// </summary>
public sealed class LayoutGeneratorFuzzTests
{
    /// <summary>The roots the layouts are made of.</summary>
    private static readonly string[] Roots =
    [
        "{ \"type\": \"Column\" }",
        "{ \"type\": \"Label\", \"text\": { \"bind\": \"Title\" } }",
        "{ \"type\": \"Label\", \"text\": { \"bind\": \"Missing\" } }",
        "{ \"type\": \"Nope\" }",
        "{ \"type\": \"Column\", \"nope\": 1, \"children\": [ { \"type\": \"Button\", \"text\": 5 } ] }",
        "{ \"type\": \"Button\", \"text\": \"Save\", \"click\": \"Save\" }",
    ];

    /// <summary>Fuzzes the generator: any damaged layout is generated for without the generator failing, and what is written parses.</summary>
    [Test]
    [Category("Fuzz")]
    public void Initialize_AnyDamagedLayout_NeverFailsAndWritesSourceThatParses() =>
        Gen.Select(Gen.Int[0, Roots.Length - 1], Gen.Int[0, 1_000], Gen.Bool, Gen.Char).Sample(
            static (root, cut, replace, letter) =>
            {
                var layout = GeneratorRun.Layout(Roots[root]);
                var at = cut % (layout.Length + 1);
                var text = replace && at < layout.Length ? $"{layout[..at]}{letter}{layout[(at + 1)..]}" : layout[..at];
                ImmutableArray<AdditionalText> files = [new LayoutText(GeneratorRun.LayoutPath, text)];
                var driver = CSharpGeneratorDriver.Create([new LayoutGenerator().AsSourceGenerator()], files, new(LanguageVersion.Preview));

                var result = driver.RunGenerators(GeneratorRun.Compile(GeneratorRun.Model)).GetRunResult();

                var parsed = result.GeneratedTrees.All(static tree => !tree.GetDiagnostics().Any());
                if (result.Results[0].Exception is not null || !parsed)
                {
                    throw new InvalidOperationException($"The generator failed or wrote source that does not parse for \"{text}\".");
                }
            },
            iter: FuzzCounts.CostlyIterations);
}
