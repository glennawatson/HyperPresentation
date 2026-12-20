// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.Models;

/// <summary>The partial declarations that reach a type the build adds members to.</summary>
/// <param name="Namespace">The namespace, or empty for the global one.</param>
/// <param name="TypeHeaders">A header such as <c>partial class Gauge</c> for each type, outermost first.</param>
[DebuggerDisplay("PartialTypeDeclaration: {Namespace} {TypeHeaders.Length} deep")]
internal sealed record PartialTypeDeclaration(string Namespace, string[] TypeHeaders)
{
    /// <summary>Compares the headers by their text, which keeps the build's cache right.</summary>
    /// <param name="other">The other declaration.</param>
    /// <returns><see langword="true"/> when both reach the same type.</returns>
    public bool Equals(PartialTypeDeclaration? other) =>
        other is not null && Namespace == other.Namespace && ArrayEquality.Equal(TypeHeaders, other.TypeHeaders);

    /// <inheritdoc/>
    public override int GetHashCode() => ArrayEquality.Combine(StringComparer.Ordinal.GetHashCode(Namespace), ArrayEquality.Hash(TypeHeaders));
}
