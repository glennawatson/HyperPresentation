// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the properties of each type of object the project's code gives to a property grid's <c>Target</c>, so the grid reads and writes
/// them without looking anything up as the program runs. The layout generator does the same for a target a layout binds.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class PropertySourceGenerator : IIncrementalGenerator
{
    /// <summary>The name of the property, and of the fluent method that sets it.</summary>
    private const string Target = "Target";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sources = context.SyntaxProvider
            .CreateSyntaxProvider(static (node, _) => GivenBy(node) is not null, Read)
            .SelectMany(static (found, _) => found)
            .Collect()
            .Select(static (found, _) => Distinct(found))
            .WithComparer(ArrayComparer<PropertySourceSpec>.Instance)
            .WithTrackingName("PropertySources");
        context.RegisterSourceOutput(sources, static (output, found) =>
        {
            if (found.Length > 0)
            {
                output.AddSource("PropertySources.g.cs", SourceText.From(PropertyItemWriter.Write(found), Encoding.UTF8));
            }
        });
    }

    /// <summary>Gets what a piece of code gives something called <c>Target</c>: the right of an assignment, or a fluent method's argument.</summary>
    /// <param name="node">The code.</param>
    /// <returns>What is given, or <see langword="null"/> when it gives none.</returns>
    private static ExpressionSyntax? GivenBy(SyntaxNode node) => node switch
    {
        AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.Text: Target } } assigned => assigned.Right,
        AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax { Name.Identifier.Text: Target } } assigned => assigned.Right,
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: Target }, ArgumentList.Arguments: { Count: 1 } arguments } => arguments[0].Expression,
        _ => null,
    };

    /// <summary>Reads the properties of what a piece of code gives a property grid.</summary>
    /// <param name="found">The code.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The properties of each type it may be, or none when the code is about something else.</returns>
    private static ImmutableArray<PropertySourceSpec> Read(GeneratorSyntaxContext found, CancellationToken token)
    {
        var model = found.SemanticModel;
        var isTarget = found.Node is AssignmentExpressionSyntax assigned
            ? PropertySourceReader.IsTarget(model.GetSymbolInfo(assigned.Left, token).Symbol)
            : model.GetSymbolInfo(found.Node, token).Symbol is IMethodSymbol { ReceiverType.Name: "PropertyGrid" };
        return isTarget
            ? ImmutableArray.Create(PropertySourceReader.Read(model.GetTypeInfo(GivenBy(found.Node)!, token).Type, model.Compilation, token))
            : ImmutableArray<PropertySourceSpec>.Empty;
    }

    /// <summary>Keeps the first of each type, in the order they were found.</summary>
    /// <param name="found">The types found.</param>
    /// <returns>Each type once.</returns>
    private static PropertySourceSpec[] Distinct(ImmutableArray<PropertySourceSpec> found)
    {
        var seen = new HashSet<string>();
        using var kept = new ArrayBuilder<PropertySourceSpec>();
        foreach (var source in found)
        {
            if (seen.Add(source.Type))
            {
                kept.Add(source);
            }
        }

        return kept.ToArray();
    }
}
