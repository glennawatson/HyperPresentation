// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperPresentation.Core.Patterns;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reports C# that compiles and then fails or is changed at run time: a constant outside the limits a property or parameter
/// declares, and an element added to a second place in a tree. It derives from <see cref="DiagnosticAnalyzer"/> because the
/// compiler runs only that.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ApiUsageAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The start of the name of every assembly whose limits are checked.</summary>
    private const string AssemblyPrefix = "HyperPresentation.";

    /// <summary>The name of the method that adds children while building in code.</summary>
    private const string ChildrenName = "Children";

    /// <summary>What the name of a class of fluent methods ends with.</summary>
    private const string FluentSuffix = "Fluent";

    /// <summary>The name of the method that puts a child in a panel.</summary>
    private const string AddName = "Add";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [Diagnostics.ArgumentOutOfLimits, Diagnostics.ArgumentUnchecked, Diagnostics.PatternUnsupported, Diagnostics.AddedTwice];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(CheckPattern, SymbolKind.Property);
        context.RegisterCompilationStartAction(static start =>
        {
            if (KnownSymbols.From(start.Compilation) is not { } symbols)
            {
                return;
            }

            start.RegisterOperationAction(node => CheckAssignment(in node, symbols), OperationKind.SimpleAssignment);
            start.RegisterOperationAction(node => CheckArguments(in node, symbols), OperationKind.Invocation, OperationKind.ObjectCreation);
            start.RegisterOperationAction(node => CheckAdds(in node, symbols), OperationKind.Block);
        });
    }

    /// <summary>Reports a pattern to be compiled ahead that the matcher does not support.</summary>
    /// <param name="context">The property.</param>
    private static void CheckPattern(SymbolAnalysisContext context)
    {
        if (PatternProperties.Pattern(context.Symbol) is not { } pattern)
        {
            return;
        }

        var problem = PatternCompiler.Compile(pattern, context.CancellationToken).Problem;
        if (problem.Length == 0)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.PatternUnsupported, context.Symbol.Locations[0], context.Symbol.Name, problem));
    }

    /// <summary>Gets whether a member's limits are the toolkit's: it is in a toolkit assembly, belongs to an element, or sets one.</summary>
    /// <param name="symbol">The member.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool IsChecked(ISymbol symbol, KnownSymbols symbols) =>
        symbol.ContainingAssembly.Name.StartsWith(AssemblyPrefix, StringComparison.Ordinal)
        || KnownSymbols.Implements(symbol.ContainingType, symbols.Element)
        || (symbol.ContainingSymbol is IMethodSymbol { IsExtensionMethod: true } method && KnownSymbols.Implements(method.Parameters[0].Type, symbols.Element));

    /// <summary>Checks a constant assigned to a property.</summary>
    /// <param name="context">The assignment.</param>
    /// <param name="symbols">The known types.</param>
    private static void CheckAssignment(in OperationAnalysisContext context, KnownSymbols symbols)
    {
        var assignment = (ISimpleAssignmentOperation)context.Operation;
        if (assignment.Target is IPropertyReferenceOperation { Property: var property } && IsChecked(property, symbols))
        {
            CheckValue(in context, property, property.Name, assignment.Value);
        }
    }

    /// <summary>Checks the constants passed to a method or constructor.</summary>
    /// <param name="context">The call.</param>
    /// <param name="symbols">The known types.</param>
    private static void CheckArguments(in OperationAnalysisContext context, KnownSymbols symbols)
    {
        if (context.Operation is IInvocationOperation invocation && IsFluentChildren(invocation.TargetMethod, symbols))
        {
            CheckChildren(in context, invocation);
        }

        var arguments = context.Operation is IInvocationOperation call ? call.Arguments : ((IObjectCreationOperation)context.Operation).Arguments;
        foreach (var argument in arguments)
        {
            if (argument.Parameter is { } parameter && IsChecked(parameter, symbols))
            {
                CheckValue(in context, parameter, parameter.Name, argument.Value);
            }
        }
    }

    /// <summary>Reports a constant outside the limits of what takes it.</summary>
    /// <param name="context">Where the problem goes.</param>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="name">Its name.</param>
    /// <param name="value">The value given.</param>
    private static void CheckValue(in OperationAnalysisContext context, ISymbol symbol, string name, IOperation value)
    {
        if (!IsKnown(value, out var known) || DeclaredLimits.Broken(symbol, known, context.CancellationToken) is not { } finding)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            finding.IsUnchecked ? Diagnostics.ArgumentUnchecked : Diagnostics.ArgumentOutOfLimits,
            value.Syntax.GetLocation(),
            value.Syntax.ToString(),
            name,
            finding.Text));
    }

    /// <summary>Gets what is known of a value where it is written: a constant, or the length of a list written out.</summary>
    /// <param name="operation">The value.</param>
    /// <param name="value">The value as the limits see it.</param>
    /// <returns><see langword="true"/> when it is known.</returns>
    private static bool IsKnown(IOperation operation, out object? value)
    {
        if (operation.ConstantValue is { HasValue: true, Value: var constant })
        {
            value = DeclaredLimits.Normalize(constant);
            return true;
        }

        value = operation switch
        {
            IConversionOperation conversion when IsKnown(conversion.Operand, out var inner) => inner,
            IArrayCreationOperation { Initializer: { } initializer } => new ListLength(initializer.ElementValues.Length),
            ICollectionExpressionOperation list when !list.Elements.Any(static item => item is ISpreadOperation) => new ListLength(list.Elements.Length),
            _ => null,
        };
        return value is not null;
    }

    /// <summary>
    /// Reports an element added a second time in a run of statements. Only statements that cannot take it out again keep it
    /// counted as added: any other call, branch or loop starts the run afresh.
    /// </summary>
    /// <param name="context">The block.</param>
    /// <param name="symbols">The known types.</param>
    private static void CheckAdds(in OperationAnalysisContext context, KnownSymbols symbols)
    {
        var placed = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var statement in ((IBlockOperation)context.Operation).Operations)
        {
            if (statement is IExpressionStatementOperation { Operation: IInvocationOperation chain } && IsFluentChildren(chain.TargetMethod, symbols))
            {
                PlaceChildren(in context, chain, placed);
                continue;
            }

            if (statement is IExpressionStatementOperation { Operation: IInvocationOperation call } && AddedTo(call, symbols) is { } add)
            {
                if (SymbolEqualityComparer.Default.Equals(add.Child, add.Panel) || !placed.Add(add.Child))
                {
                    context.ReportDiagnostic(Diagnostic.Create(Diagnostics.AddedTwice, call.Syntax.GetLocation(), add.Child.Name));
                }

                continue;
            }

            Forget(statement, placed);
        }
    }

    /// <summary>Gets whether a method is one that adds children while building in code.</summary>
    /// <param name="method">The method.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsFluentChildren(IMethodSymbol method, KnownSymbols symbols) =>
        method is { Name: ChildrenName, IsExtensionMethod: true }
        && method.ContainingType.Name.EndsWith(FluentSuffix, StringComparison.Ordinal)
        && KnownSymbols.Implements((method.ReducedFrom ?? method).Parameters[0].Type, symbols.Element);

    /// <summary>Gets the values written out as a call's children.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Each child, or none when the children come from somewhere else.</returns>
    private static ImmutableArray<IOperation> Children(IInvocationOperation call) => Unwrap(call.Arguments[call.Arguments.Length - 1].Value) switch
    {
        ICollectionExpressionOperation list => list.Elements,
        IArrayCreationOperation { Initializer: { } initializer } => initializer.ElementValues,
        _ => ImmutableArray<IOperation>.Empty,
    };

    /// <summary>Gets an operation without the conversions around it.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The operation converted.</returns>
    private static IOperation Unwrap(IOperation operation) =>
        operation is IConversionOperation conversion ? Unwrap(conversion.Operand) : operation;

    /// <summary>Reports an element one call adds twice, or adds to itself.</summary>
    /// <param name="context">Where the problem goes.</param>
    /// <param name="call">The call.</param>
    private static void CheckChildren(in OperationAnalysisContext context, IInvocationOperation call)
    {
        var panel = Held(call.Instance ?? call.Arguments[0].Value);
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var value in Children(call))
        {
            if (Held(value) is { } child && (SymbolEqualityComparer.Default.Equals(child, panel) || !seen.Add(child)))
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.AddedTwice, value.Syntax.GetLocation(), child.Name));
            }
        }
    }

    /// <summary>Counts a call's children as added, reporting one an earlier statement added.</summary>
    /// <param name="context">The block.</param>
    /// <param name="call">The call.</param>
    /// <param name="placed">The elements counted as added.</param>
    private static void PlaceChildren(in OperationAnalysisContext context, IInvocationOperation call, HashSet<ISymbol> placed)
    {
        var mine = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var value in Children(call))
        {
            if (Held(value) is { } child && mine.Add(child) && !placed.Add(child))
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.AddedTwice, value.Syntax.GetLocation(), child.Name));
            }
        }
    }

    /// <summary>Forgets the elements a statement may have taken out of their place.</summary>
    /// <param name="statement">The statement.</param>
    /// <param name="placed">The elements counted as added.</param>
    private static void Forget(IOperation statement, HashSet<ISymbol> placed)
    {
        if (statement is not (IExpressionStatementOperation or IVariableDeclarationGroupOperation))
        {
            placed.Clear();
            return;
        }

        foreach (var operation in statement.Descendants())
        {
            if (operation is IInvocationOperation or IConditionalOperation or ISwitchExpressionOperation)
            {
                placed.Clear();
                return;
            }

            if (operation is IAssignmentOperation assignment && Held(assignment.Target) is { } target)
            {
                _ = placed.Remove(target);
            }
        }
    }

    /// <summary>Gets the child and panel of a call that adds one local or parameter to a panel.</summary>
    /// <param name="call">The call.</param>
    /// <param name="symbols">The known types.</param>
    /// <returns>The pair, or <see langword="null"/> for any other call.</returns>
    private static Placement? AddedTo(IInvocationOperation call, KnownSymbols symbols)
    {
        var method = call.TargetMethod;
        if (method.Name != AddName || call.Arguments.IsEmpty)
        {
            return null;
        }

        var panel = call.Instance ?? call.Arguments[0].Value;
        if (panel.Type is not { } type || !symbols.IsPanel(type) || Held(call.Arguments[call.Arguments.Length - 1].Value) is not { } child)
        {
            return null;
        }

        var last = method.Parameters[method.Parameters.Length - 1].Type;
        return KnownSymbols.Implements(last, symbols.Element) ? new(child, Held(panel)) : null;
    }

    /// <summary>Gets the local or parameter an operation reads, through any conversion.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The symbol, or <see langword="null"/> for any other operation.</returns>
    private static ISymbol? Held(IOperation operation) => operation switch
    {
        IConversionOperation conversion => Held(conversion.Operand),
        ILocalReferenceOperation local => local.Local,
        IParameterReferenceOperation parameter => parameter.Parameter,
        _ => null,
    };

    /// <summary>One element put in a panel.</summary>
    /// <param name="Child">The element's local or parameter.</param>
    /// <param name="Panel">The panel's, or <see langword="null"/> when it is not a local or parameter.</param>
    private sealed record Placement(ISymbol Child, ISymbol? Panel);
}
