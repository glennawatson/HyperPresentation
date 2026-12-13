// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>Plans a member's arguments and writes the statement that calls it with them.</summary>
internal static class MemberCalls
{
    /// <summary>Plans the arguments of a member: an out argument needs none, every other one a plan.</summary>
    /// <param name="context">What the test class gives.</param>
    /// <param name="method">The member.</param>
    /// <param name="depth">How many constructors deep the arguments may be built.</param>
    /// <returns>The plans, <see langword="null"/> for an out argument, or <see langword="null"/> when an argument cannot be made.</returns>
    internal static Recipe?[]? PlanArguments(FuzzContext context, IMethodSymbol method, int depth)
    {
        if (method.IsGenericMethod || method.IsVararg || IsObsolete(method))
        {
            return null;
        }

        var plans = new Recipe?[method.Parameters.Length];
        for (var i = 0; i < plans.Length; i++)
        {
            var parameter = method.Parameters[i];
            if (parameter.RefKind == RefKind.Out)
            {
                continue;
            }

            if (Recipes.Plan(context, parameter.Type, depth) is not { } plan)
            {
                return null;
            }

            plans[i] = plan;
        }

        return plans;
    }

    /// <summary>Writes the statement that calls a member, adding the locals its by-reference arguments need.</summary>
    /// <param name="method">The member.</param>
    /// <param name="arguments">The plans of its arguments.</param>
    /// <param name="target">The expression the member is called on: a value, or the type for a static member.</param>
    /// <param name="call">The call the arguments are drawn for.</param>
    /// <param name="locals">The statements written before the call, which gains the locals.</param>
    /// <returns>The statement.</returns>
    internal static string Invoke(IMethodSymbol method, Recipe?[] arguments, string target, CallBuilder call, PooledStringBuilder locals)
    {
        var written = new string[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            written[i] = Argument(method.Parameters[i], arguments[i], i, call, locals);
        }

        return Statement(method, target, written);
    }

    /// <summary>Writes the statement that calls a member with written arguments, discarding what it returns.</summary>
    /// <param name="method">The member.</param>
    /// <param name="target">The expression the member is called on: a value, or the type for a static member.</param>
    /// <param name="arguments">The written arguments.</param>
    /// <returns>The statement.</returns>
    internal static string Statement(IMethodSymbol method, string target, string[] arguments)
    {
        if (method.AssociatedSymbol is IPropertySymbol property && method.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet)
        {
            return Property(method, property, target, arguments);
        }

        var invocation = $"{target}.{Symbols.Identifier(method.Name)}({string.Join(", ", arguments)})";
        return method.ReturnsVoid ? $"{invocation};" : $"_ = {invocation};";
    }

    /// <summary>Writes one argument, declaring a local for one passed by reference.</summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="plan">The argument's plan, or <see langword="null"/> for an out argument.</param>
    /// <param name="index">The argument's place.</param>
    /// <param name="call">The call the argument is drawn for.</param>
    /// <param name="locals">The statements written before the call.</param>
    /// <returns>The argument.</returns>
    private static string Argument(IParameterSymbol parameter, Recipe? plan, int index, CallBuilder call, PooledStringBuilder locals)
    {
        if (plan is null)
        {
            return $"out {Symbols.Full(parameter.Type)} _";
        }

        var value = RecipeWriter.WriteTyped(plan, call);
        if (parameter.RefKind == RefKind.None)
        {
            return value;
        }

        var local = $"a{index.ToString(CultureInfo.InvariantCulture)}";
        _ = locals.Append("var ").Append(local).Append(" = ").Append(value).Append(";\n");
        return $"{(parameter.RefKind == RefKind.Ref ? "ref" : "in")} {local}";
    }

    /// <summary>Writes the statement that reads or writes a property or indexer.</summary>
    /// <param name="method">The accessor.</param>
    /// <param name="property">The property.</param>
    /// <param name="target">The expression the property is read on.</param>
    /// <param name="arguments">The written arguments, the value last for a setter.</param>
    /// <returns>The statement.</returns>
    private static string Property(IMethodSymbol method, IPropertySymbol property, string target, string[] arguments)
    {
        // A setter's value comes after the indexes an indexer takes.
        var setter = method.MethodKind == MethodKind.PropertySet;
        var indexes = setter ? arguments.Length - 1 : arguments.Length;
        var access = property.IsIndexer
            ? $"{target}[{string.Join(", ", arguments, 0, indexes)}]"
            : $"{target}.{Symbols.Identifier(property.Name)}";
        return setter ? $"{access} = {arguments[indexes]};" : $"_ = {access};";
    }

    /// <summary>Gets whether a member, or the property it reads or writes, is marked obsolete, whose call the compiler would warn of.</summary>
    /// <param name="method">The member.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsObsolete(IMethodSymbol method) => HasObsolete(method) || (method.AssociatedSymbol is { } owner && HasObsolete(owner));

    /// <summary>Gets whether a symbol carries the obsolete attribute.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool HasObsolete(ISymbol symbol)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is { } kind && Symbols.IsSystem(kind, "ObsoleteAttribute"))
            {
                return true;
            }
        }

        return false;
    }
}
