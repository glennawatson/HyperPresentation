// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Finds the partial methods the hand-written half of a view implements to finish its tree or bindings, so the generated half
/// declares them with the same modifiers and calls them. A hook the class does not write is neither declared nor called.
/// </summary>
internal static class HookReader
{
    /// <summary>The hook called once the tree is built.</summary>
    internal const string Built = "OnBuilt";

    /// <summary>The hook called once the bindings are made.</summary>
    internal const string Bound = "OnBound";

    /// <summary>The parameters of the bound hook: the view model and the bindings.</summary>
    private const int BoundParameters = 2;

    /// <summary>Reads the hooks of the class a plan builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    internal static void Read(LayoutContext context, ViewPlan plan)
    {
        var type = context.Symbols.Compilation.GetTypeByMetadataName(plan.FullName);
        plan.BuiltHook = Find(type, Built, 1) is { } built ? Modifiers(built) : string.Empty;
        plan.BoundHook = Find(type, Bound, BoundParameters) is { } bound ? Modifiers(bound) : string.Empty;
    }

    /// <summary>Gets the class of a layout with an error, with its hooks as the hand-written half writes them.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <returns>The class.</returns>
    internal static UnfinishedView Declare(LayoutContext context, ViewPlan plan)
    {
        var type = context.Symbols.Compilation.GetTypeByMetadataName(plan.FullName);
        return new(plan.Layout, plan.Namespace, plan.ClassName, Declaration(Find(type, Built, 1)), Declaration(Find(type, Bound, BoundParameters)));
    }

    /// <summary>Finds a partial void method the class writes.</summary>
    /// <param name="type">The class, or <see langword="null"/> when there is no hand-written half.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="parameters">The method's parameter count.</param>
    /// <returns>The method, or <see langword="null"/> when the class does not write it.</returns>
    private static IMethodSymbol? Find(INamedTypeSymbol? type, string name, int parameters)
    {
        if (type is null)
        {
            return null;
        }

        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { ReturnsVoid: true } method && method.Parameters.Length == parameters)
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Gets the modifiers of a hook as they are written; both halves of a partial method have the same.</summary>
    /// <param name="hook">The hook.</param>
    /// <returns>The modifiers, such as <c>private partial</c>.</returns>
    private static string Modifiers(IMethodSymbol hook)
    {
        var written = ((MethodDeclarationSyntax)hook.DeclaringSyntaxReferences[0].GetSyntax()).Modifiers;
        var words = new string[written.Count];
        for (var i = 0; i < words.Length; i++)
        {
            words[i] = written[i].Text;
        }

        return string.Join(" ", words);
    }

    /// <summary>Writes the declaration of a hook.</summary>
    /// <param name="hook">The hook, or <see langword="null"/>.</param>
    /// <returns>The declaration, or empty for no hook.</returns>
    private static string Declaration(IMethodSymbol? hook)
    {
        if (hook is null)
        {
            return string.Empty;
        }

        var parameters = new string[hook.Parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            parameters[i] = $"{Names.Annotated(hook.Parameters[i].Type)} {hook.Parameters[i].Name}";
        }

        return $"{Modifiers(hook)} void {hook.Name}({string.Join(", ", parameters)});";
    }
}
