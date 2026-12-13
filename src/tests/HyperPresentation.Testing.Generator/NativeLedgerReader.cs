// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Reads the public types of a library that only works against a native window system, GPU or screen reader service, for a ledger
/// class that gives each a reason it is not fuzzed.
/// </summary>
internal static class NativeLedgerReader
{
    /// <summary>Reads a ledger class, which may list several libraries.</summary>
    /// <param name="source">The class and its attributes.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    /// <returns>The model, or <see langword="null"/> when the target is no class.</returns>
    internal static NativeLedgerModel? Read(GeneratorAttributeSyntaxContext source, CancellationToken cancellationToken)
    {
        if (source.TargetSymbol is not INamedTypeSymbol owner)
        {
            return null;
        }

        var reasons = Symbols.TypeArguments(owner, TestingNames.FuzzedElsewhere);
        using var exported = new ArrayBuilder<INamedTypeSymbol>();
        using var unlisted = new ArrayBuilder<string>();
        foreach (var attribute in source.Attributes)
        {
            if (Symbols.TypeArgument(attribute, 0) is not { } library)
            {
                continue;
            }

            foreach (var type in Symbols.Exported(library.ContainingAssembly, cancellationToken))
            {
                exported.Add(type);
                if (HasCode(type) && !Symbols.ContainsDefinition(reasons, type))
                {
                    unlisted.Add(type.ToDisplayString());
                }
            }
        }

        var all = exported.ToArray();
        using var stale = new ArrayBuilder<string>();
        foreach (var reason in reasons)
        {
            if (!Array.Exists(all, type => Symbols.SameDefinition(type, reason)))
            {
                stale.Add(reason.ToDisplayString());
            }
        }

        return new(
            owner.ContainingNamespace.IsGlobalNamespace ? string.Empty : owner.ContainingNamespace.ToDisplayString(),
            owner.Name,
            unlisted.ToArray(),
            stale.ToArray());
    }

    /// <summary>
    /// Gets whether a type has code to drive: it is not an interface, an enumeration, a delegate or a plain attribute, nor a type the
    /// SDK adds, such as the macOS SDK's <c>ObjCRuntime.__Registrar__</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it needs a reason.</returns>
    private static bool HasCode(INamedTypeSymbol type) =>
        type.TypeKind is not (TypeKind.Interface or TypeKind.Enum or TypeKind.Delegate)
        && !type.Name.StartsWith("__", StringComparison.Ordinal)
        && !(type.BaseType is { } baseType && Symbols.IsSystem(baseType, nameof(Attribute)));
}
