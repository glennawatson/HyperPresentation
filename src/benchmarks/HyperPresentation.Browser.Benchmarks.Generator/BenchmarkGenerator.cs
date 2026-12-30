// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Icons;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>
/// Writes, for each method marked as a benchmark, the code that makes its class, gives it its parameters and calls it, and the
/// list of them all. A page that measures benchmarks in a browser then finds and calls them with no reflection. The compiler's
/// <see cref="IIncrementalGenerator"/> is the contract it loads a generator through.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class BenchmarkGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(BenchmarkModels.Benchmark, static (node, _) => node is MethodDeclarationSyntax, BenchmarkModels.Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .WithTrackingName("Benchmarks");

        context.RegisterSourceOutput(
            models,
            static (output, model) => output.AddSource(BenchmarkWriter.HintName(model), SourceText.From(BenchmarkWriter.Write(model), Encoding.UTF8)));

        // The list takes only the names, so a change inside a benchmark leaves it as it was.
        var holders = models
            .Select(static (model, _) => model.Holder)
            .Collect()
            .Select(static (names, _) =>
            {
                var sorted = names.ToArray();
                Array.Sort(sorted, StringComparer.Ordinal);
                return new EquatableArray<string>(sorted);
            })
            .WithTrackingName("BenchmarkCatalog");

        context.RegisterSourceOutput(
            holders,
            static (output, names) => output.AddSource("BenchmarkCatalog.g.cs", SourceText.From(BenchmarkWriter.WriteCatalog(names), Encoding.UTF8)));
    }
}
