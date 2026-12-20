// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.Models;

/// <summary>A class that declares observables for the build to write.</summary>
/// <param name="Declaration">The partial declarations that reach the class.</param>
/// <param name="HintName">The name of the file written for it.</param>
/// <param name="Properties">Its observables, in the order they are declared.</param>
[DebuggerDisplay("ObservableClassInfo: {HintName}")]
internal sealed record ObservableClassInfo(PartialTypeDeclaration Declaration, string HintName, ObservablePropertyInfo[] Properties)
{
    /// <summary>Compares the observables one by one, which keeps the build's cache right.</summary>
    /// <param name="other">The other class.</param>
    /// <returns><see langword="true"/> when the same file is written for both.</returns>
    public bool Equals(ObservableClassInfo? other) =>
        other is not null && HintName == other.HintName && Declaration.Equals(other.Declaration) && ArrayEquality.Equal(Properties, other.Properties);

    /// <inheritdoc/>
    public override int GetHashCode() => ArrayEquality.Combine(StringComparer.Ordinal.GetHashCode(HintName), ArrayEquality.Hash(Properties));
}
