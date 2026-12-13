// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Benchmarks.Generator;

/// <summary>
/// Writes the list of benchmark cases the allocation harness runs, from the BenchmarkDotNet attributes. Each stage carries plain
/// arrays of value records, compared item by item through <see cref="ArrayComparer{T}"/>, so an edit that changes no benchmark
/// is cached. Derives from no type of ours: Roslyn requires <see cref="IIncrementalGenerator"/>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class BenchmarkCaseGenerator : IIncrementalGenerator
{
    /// <summary>The BenchmarkDotNet attribute namespace.</summary>
    private const string Attributes = "BenchmarkDotNet.Attributes.";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var benchmarks = context.SyntaxProvider
            .ForAttributeWithMetadataName($"{Attributes}BenchmarkAttribute", static (node, _) => node is MethodDeclarationSyntax, ModelReader.Benchmark)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!.Value)
            .WithTrackingName("Benchmarks")
            .Collect()
            .Select(static (all, _) => Copy(all))
            .WithComparer(ArrayComparer<BenchmarkModel>.Instance)
            .WithTrackingName("BenchmarkList");

        var hooks = Hooks(in context, "GlobalSetupAttribute", HookKind.GlobalSetup)
            .Combine(Hooks(in context, "GlobalCleanupAttribute", HookKind.GlobalCleanup))
            .Combine(Hooks(in context, "IterationSetupAttribute", HookKind.IterationSetup))
            .Combine(Hooks(in context, "IterationCleanupAttribute", HookKind.IterationCleanup))
            .Select(static (all, _) => Join(all.Left.Left.Left, all.Left.Left.Right, all.Left.Right, all.Right))
            .WithComparer(ArrayComparer<HookModel>.Instance)
            .WithTrackingName("HookList");

        var parameters = Members(in context, "ParamsAttribute", ModelReader.Declared)
            .Combine(Members(in context, "ParamsSourceAttribute", ModelReader.FromSource))
            .Combine(Members(in context, "ParamsAllValuesAttribute", ModelReader.AllValues))
            .Select(static (all, _) => Join(all.Left.Left, all.Left.Right, all.Right, []))
            .WithComparer(ArrayComparer<ParameterModel>.Instance)
            .WithTrackingName("ParameterList");

        var everything = benchmarks.Combine(hooks).Combine(parameters);
        context.RegisterSourceOutput(everything, static (output, all) =>
            output.AddSource("GeneratedCases.g.cs", SourceText.From(CaseEmitter.Emit(all.Left.Left, all.Left.Right, all.Right), Encoding.UTF8)));
    }

    /// <summary>Reads one kind of hook into a collected array.</summary>
    /// <param name="context">The initialization context.</param>
    /// <param name="attribute">The hook attribute's class name.</param>
    /// <param name="kind">The hook kind.</param>
    /// <returns>The collected hooks.</returns>
    private static IncrementalValueProvider<HookModel[]> Hooks(in IncrementalGeneratorInitializationContext context, string attribute, HookKind kind) =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName($"{Attributes}{attribute}", static (node, _) => node is MethodDeclarationSyntax, (ctx, ct) => ModelReader.Hook(ctx, kind, ct))
            .Where(static model => model is not null)
            .Select(static (model, _) => model!.Value)
            .Collect()
            .Select(static (all, _) => Copy(all))
            .WithComparer(ArrayComparer<HookModel>.Instance);

    /// <summary>Reads one kind of parameter attribute into a collected array.</summary>
    /// <param name="context">The initialization context.</param>
    /// <param name="attribute">The parameter attribute's class name.</param>
    /// <param name="read">Reads one member.</param>
    /// <returns>The collected parameter models.</returns>
    private static IncrementalValueProvider<ParameterModel[]> Members(
        in IncrementalGeneratorInitializationContext context,
        string attribute,
        Func<GeneratorAttributeSyntaxContext, System.Threading.CancellationToken, ParameterModel?> read) =>
        context.SyntaxProvider
            .ForAttributeWithMetadataName($"{Attributes}{attribute}", static (node, _) => node is PropertyDeclarationSyntax or VariableDeclaratorSyntax, read)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!.Value)
            .Collect()
            .Select(static (all, _) => Copy(all))
            .WithComparer(ArrayComparer<ParameterModel>.Instance);

    /// <summary>Copies what a stage collected into a plain array the next stage compares item by item.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="all">The collected items.</param>
    /// <returns>The items.</returns>
    private static T[] Copy<T>(ImmutableArray<T> all)
    {
        if (all.IsDefaultOrEmpty)
        {
            return [];
        }

        var items = new T[all.Length];
        all.CopyTo(items);
        return items;
    }

    /// <summary>Joins four collected arrays, in order, into one.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="first">The first array.</param>
    /// <param name="second">The second array.</param>
    /// <param name="third">The third array.</param>
    /// <param name="fourth">The fourth array.</param>
    /// <returns>One array.</returns>
    private static T[] Join<T>(T[] first, T[] second, T[] third, T[] fourth)
    {
        var joined = new T[first.Length + second.Length + third.Length + fourth.Length];
        first.CopyTo(joined, 0);
        second.CopyTo(joined, first.Length);
        third.CopyTo(joined, first.Length + second.Length);
        fourth.CopyTo(joined, first.Length + second.Length + third.Length);
        return joined;
    }
}
