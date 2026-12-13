// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>What a fuzz class says other tests cover, read from its attributes for one read of the class.</summary>
/// <param name="Explained">The members left to their own tests, as <c>Type.Member</c>.</param>
/// <param name="FuzzedElsewhere">The types other tests fuzz.</param>
/// <param name="Owned">The types whose assignable types a test of their own fuzzes, such as every element.</param>
/// <param name="Supplied">The parameter types only another test supplies.</param>
[DebuggerDisplay("PublicApiRules: {Explained.Count} explained")]
internal sealed record PublicApiRules(HashSet<string> Explained, ITypeSymbol[] FuzzedElsewhere, ITypeSymbol[] Owned, ITypeSymbol[] Supplied)
{
    /// <summary>Reads the rules from a fuzz class's attributes.</summary>
    /// <param name="owner">The fuzz class.</param>
    /// <returns>The rules.</returns>
    internal static PublicApiRules Read(INamedTypeSymbol owner) => new(
        Symbols.TextArguments(owner, TestingNames.Explained),
        Symbols.TypeArguments(owner, TestingNames.FuzzedElsewhere),
        Symbols.TypeArguments(owner, TestingNames.OwnedElsewhere),
        Symbols.TypeArguments(owner, TestingNames.SuppliedElsewhere));
}
