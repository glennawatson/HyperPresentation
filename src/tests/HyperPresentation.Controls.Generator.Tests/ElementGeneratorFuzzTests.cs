// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the element generator on its own. It is fed classes of every shape that carry the marker attribute, with any shape, name, modifier and
/// constructor; it must never fail, and every file it writes must be C# that parses.
/// </summary>
public sealed class ElementGeneratorFuzzTests
{
    /// <summary>The most characters of a generated name.</summary>
    private const int LongestName = 8;

    /// <summary>The modifiers a marked class may have.</summary>
    private static readonly string[] Modifiers = ["public sealed partial", "public abstract partial", "internal partial", "public partial", "public sealed", "static"];

    /// <summary>The interface lists that mark a class for generation, with and without a shape interface.</summary>
    private static readonly string[] Markers =
    [
        "HyperPresentation.Controls.Elements.IGenerated",
        "HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.IPanel",
        "HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.IHorizontal",
        "HyperPresentation.Controls.Elements.IGenerated, HyperPresentation.Controls.Elements.IRowView",
    ];

    /// <summary>The members a marked class may have.</summary>
    private static readonly string[] Members = [string.Empty, "public {0}() { }", "private {0}() { }", "public {0}(int unused) { }", "public int Size { get; set; }", "public void Run() { }"];

    /// <summary>Fuzzes the generator: any marked class of any shape is generated for without the generator failing, and what is written parses.</summary>
    [Test]
    [Category("Fuzz")]
    public void Initialize_AnyMarkedClass_NeverFailsAndWritesSourceThatParses() =>
        Gen.Select(
            Gen.String[Gen.Char.AlphaNumeric, 0, LongestName],
            Gen.Int[0, Modifiers.Length - 1],
            Gen.Int[0, Members.Length - 1],
            Gen.Int[0, Markers.Length - 1]).Sample(
            static (suffix, modifier, member, marker) =>
            {
                var name = $"Gadget{suffix}";
                var body = Members[member].Replace("{0}", name, StringComparison.Ordinal);
                var source = $$"""
                    namespace Sample
                    {
                        {{Modifiers[modifier]}} class {{name}} : {{Markers[marker]}} { {{body}} }
                    }
                    """;
                var driver = CSharpGeneratorDriver.Create([new ElementGenerator().AsSourceGenerator()], [], new(LanguageVersion.Preview));

                var result = driver.RunGenerators(GeneratorRun.Compile(source)).GetRunResult();

                var parsed = result.GeneratedTrees.All(static tree => !tree.GetDiagnostics().Any());
                if (result.Results[0].Exception is not null || !parsed)
                {
                    throw new InvalidOperationException($"The generator failed or wrote source that does not parse for {Modifiers[modifier]} class {name}.");
                }
            },
            iter: FuzzCounts.CostlyIterations);
}
