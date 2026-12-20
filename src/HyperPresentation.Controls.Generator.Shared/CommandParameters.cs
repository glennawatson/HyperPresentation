// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Tells what a command takes. <c>ICommand</c> takes any <c>object</c>, so the compiler cannot check it, but a typed command looks
/// inside the object for its own type. Nothing converts the value on the way, so an <c>int</c> does not run a command of <c>double</c>.
/// </summary>
internal static class CommandParameters
{
    /// <summary>The metadata name of the interface every ReactiveUI command has, whichever ReactiveUI package it comes from.</summary>
    private const string ReactiveCommand = "IReactiveCommand`2";

    /// <summary>Gets the type a ReactiveUI command takes; it throws when it is run with anything else.</summary>
    /// <param name="command">The command's type.</param>
    /// <returns>The type, or <see langword="null"/> for any other command.</returns>
    internal static ITypeSymbol? OfReactive(ITypeSymbol? command)
    {
        if (command is null)
        {
            return null;
        }

        if (command is INamedTypeSymbol named && IsReactive(named))
        {
            return named.TypeArguments[0];
        }

        foreach (var face in command.AllInterfaces)
        {
            if (IsReactive(face))
            {
                return face.TypeArguments[0];
            }
        }

        return null;
    }

    /// <summary>Gets the type a command's typed <c>Execute</c> takes, as a ReactiveUI command's does.</summary>
    /// <param name="command">The command's type.</param>
    /// <returns>The type of the first <c>Execute</c> of one parameter that is not <c>object</c>, or <see langword="null"/> when it has none.</returns>
    internal static ITypeSymbol? OfExecute(ITypeSymbol command)
    {
        for (var at = command; at is not null; at = at.BaseType)
        {
            foreach (var member in at.GetMembers("Execute"))
            {
                if (member is IMethodSymbol { Parameters.Length: 1 } method && method.Parameters[0].Type.SpecialType != SpecialType.System_Object)
                {
                    return method.Parameters[0].Type;
                }
            }
        }

        return null;
    }

    /// <summary>Gets whether no value of a type, held as an <c>object</c>, can be one a command takes.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="value">The type of the values.</param>
    /// <param name="taken">The type the command takes.</param>
    /// <returns><see langword="true"/> when running the command with one always fails.</returns>
    internal static bool Refuses(Compilation compilation, ITypeSymbol value, ITypeSymbol taken)
    {
        if (IsOpen(value) || IsOpen(taken))
        {
            return false;
        }

        var conversion = compilation.ClassifyConversion(Bare(value), Bare(taken));
        return !conversion.IsIdentity && !conversion.IsReference && !conversion.IsBoxing && !conversion.IsUnboxing;
    }

    /// <summary>Gets whether a type says that a command takes nothing, or a signal carries nothing.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for ReactiveUI.Primitives' <c>RxVoid</c> and System.Reactive's <c>Unit</c>.</returns>
    internal static bool IsNothing(ITypeSymbol type) => type.ToDisplayString() is "ReactiveUI.Primitives.RxVoid" or "System.Reactive.Unit";

    /// <summary>Gets whether a command needs a value, so running it with none gives it one nobody chose.</summary>
    /// <param name="taken">The type the command takes.</param>
    /// <returns><see langword="true"/> unless it takes nothing, or a value that can be <see langword="null"/>.</returns>
    internal static bool NeedsValue(ITypeSymbol taken) =>
        !IsNothing(taken)
        && (taken.IsValueType ? taken.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T : taken.NullableAnnotation == NullableAnnotation.NotAnnotated);

    /// <summary>Says what a command takes, for a problem's message.</summary>
    /// <param name="taken">The type the command takes.</param>
    /// <returns>The type's name, or <c>nothing</c>.</returns>
    internal static string Shown(ITypeSymbol taken) => IsNothing(taken) ? "nothing" : taken.ToDisplayString();

    /// <summary>Gets whether what a type holds is not known when the project is built.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for a type parameter, <c>dynamic</c>, and a type the compiler reports as missing.</returns>
    private static bool IsOpen(ITypeSymbol type) => type.TypeKind is TypeKind.TypeParameter or TypeKind.Dynamic or TypeKind.Error;

    /// <summary>Gets a type as it is when held as an <c>object</c>: a value that can be <see langword="null"/> is held as its own type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The type, without <c>Nullable&lt;T&gt;</c>.</returns>
    private static ITypeSymbol Bare(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

    /// <summary>Gets whether a type is the interface of ReactiveUI's typed commands.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for <c>IReactiveCommand&lt;TParam, TResult&gt;</c> in <c>ReactiveUI</c> or <c>ReactiveUI.Reactive</c>.</returns>
    private static bool IsReactive(INamedTypeSymbol type) =>
        type.MetadataName == ReactiveCommand && type.ContainingNamespace.ToDisplayString() is "ReactiveUI" or "ReactiveUI.Reactive";
}
