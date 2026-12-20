// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>Checks the C# calls that run a command from a signal, such as <c>slider.ValueChangedCommand(command, onError, bindings)</c>.</summary>
internal static class CommandCallChecks
{
    /// <summary>What the name of a method that runs a command from a signal ends with, after the signal's name.</summary>
    private const string MethodSuffix = "Command";

    /// <summary>What the name of a class of fluent methods ends with.</summary>
    private const string FluentSuffix = "Fluent";

    /// <summary>The place of the command among the arguments: after the element.</summary>
    private const int CommandPlace = 1;

    /// <summary>Reports a ReactiveUI command that does not take what the signal carries.</summary>
    /// <param name="context">The call.</param>
    /// <param name="symbols">The known types.</param>
    internal static void Check(in OperationAnalysisContext context, KnownSymbols symbols)
    {
        var call = (IInvocationOperation)context.Operation;
        if (SignalOf(call.TargetMethod) is not { } signal || call.Arguments.Length <= CommandPlace)
        {
            return;
        }

        var given = Unwrap(call.Arguments[CommandPlace].Value);
        if (given.Type is not { } type || CommandParameters.OfReactive(symbols.IsCommand(type) ? type : symbols.ObservedBy(type)) is not { } taken)
        {
            return;
        }

        var carried = signal.Type;
        if (CommandParameters.IsNothing(carried))
        {
            if (CommandParameters.NeedsValue(taken))
            {
                context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CommandArgumentMissing, given.Syntax.GetLocation(), given.Syntax.ToString(), CommandParameters.Shown(taken), signal.Name));
            }

            return;
        }

        if (!CommandParameters.Refuses(symbols.Compilation, carried, taken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Diagnostics.WrongCommandArgument,
            given.Syntax.GetLocation(),
            given.Syntax.ToString(),
            CommandParameters.Shown(taken),
            signal.Name,
            carried.ToDisplayString()));
    }

    /// <summary>Gets the signal a method runs a command from. The handler method written beside it says what the signal carries.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The signal, or <see langword="null"/> for any other method.</returns>
    private static CarriedSignal? SignalOf(IMethodSymbol method)
    {
        if (!method.IsExtensionMethod
            || !method.Name.EndsWith(MethodSuffix, StringComparison.Ordinal)
            || !method.ContainingType.Name.EndsWith(FluentSuffix, StringComparison.Ordinal))
        {
            return null;
        }

        var name = method.Name.Substring(0, method.Name.Length - MethodSuffix.Length);
        foreach (var member in method.ContainingType.GetMembers($"On{name}"))
        {
            if (member is IMethodSymbol { Parameters.Length: > CommandPlace } handler && handler.Parameters[CommandPlace].Type is INamedTypeSymbol { TypeArguments.Length: 1 } taker)
            {
                return new(name, taker.TypeArguments[0]);
            }
        }

        return null;
    }

    /// <summary>Gets an operation without the conversions around it.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The operation converted.</returns>
    private static IOperation Unwrap(IOperation operation) => operation is IConversionOperation conversion ? Unwrap(conversion.Operand) : operation;

    /// <summary>A signal, and what it carries.</summary>
    /// <param name="Name">The signal's property.</param>
    /// <param name="Type">The type of its values.</param>
    private sealed record CarriedSignal(string Name, ITypeSymbol Type);
}
