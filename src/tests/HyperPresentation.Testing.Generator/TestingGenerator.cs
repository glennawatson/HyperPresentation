// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Writes, for the test projects, what the tests used to find through reflection: the fuzz calls of a library's public API, the
/// catalogue of its elements, and the list of its public types. Each attribute-marked class's part is read into a model of plain
/// values that compares item by item, so an edit that changes nothing the class reads is cached. Derives from no type of ours:
/// Roslyn requires <see cref="IIncrementalGenerator"/>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class TestingGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var fuzzers = context.SyntaxProvider
            .ForAttributeWithMetadataName(TestingNames.FuzzPublicApi, static (node, _) => node is ClassDeclarationSyntax, PublicApiReader.Read)
            .Where(static model => model is not null)
            .WithTrackingName("PublicApiModels");
        context.RegisterSourceOutput(fuzzers, static (output, model) =>
            output.AddSource($"{model!.Namespace}.{model.ClassName}.g.cs", SourceText.From(PublicApiWriter.Write(model), Encoding.UTF8)));

        var catalogues = context.SyntaxProvider
            .ForAttributeWithMetadataName(TestingNames.ElementCatalogue, static (node, _) => node is ClassDeclarationSyntax, ElementCatalogueReader.Read)
            .Where(static model => model is not null)
            .WithTrackingName("ElementCatalogueModels");
        context.RegisterSourceOutput(catalogues, static (output, model) =>
            output.AddSource($"{model!.Namespace}.{model.ClassName}.g.cs", SourceText.From(ElementCatalogueWriter.Write(model), Encoding.UTF8)));

        var ledgers = context.SyntaxProvider
            .ForAttributeWithMetadataName(TestingNames.NativeApiLedger, static (node, _) => node is ClassDeclarationSyntax, NativeLedgerReader.Read)
            .Where(static model => model is not null)
            .WithTrackingName("NativeLedgerModels");
        context.RegisterSourceOutput(ledgers, static (output, model) =>
            output.AddSource($"{model!.Namespace}.{model.ClassName}.g.cs", SourceText.From(NativeLedgerWriter.Write(model), Encoding.UTF8)));
    }
}
