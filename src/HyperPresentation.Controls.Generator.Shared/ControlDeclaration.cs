// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator;

/// <summary>A control a layout declares, as plain values read from the layout's text alone.</summary>
/// <param name="Path">The layout file's path.</param>
/// <param name="Namespace">The class's namespace.</param>
/// <param name="ClassName">The class's name.</param>
/// <param name="Members">The properties, services and signals, in the order written.</param>
/// <param name="Content">The property of the part that takes children, or empty.</param>
/// <param name="Parts">The named elements, which the class has as properties.</param>
/// <param name="Uses">Every element type name the layout's text mentions, which finds controls that hold themselves.</param>
[DebuggerDisplay("ControlDeclaration: {Namespace}.{ClassName}")]
internal sealed record ControlDeclaration(string Path, string Namespace, string ClassName, ControlMember[] Members, string Content, ControlPart[] Parts, string[] Uses)
{
    /// <summary>Gets the class's full name.</summary>
    internal string FullName => $"{Namespace}.{ClassName}";

    /// <summary>Gets whether another declaration is the same, comparing the members and names item by item.</summary>
    /// <param name="other">The other declaration.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    public bool Equals(ControlDeclaration? other) =>
        other is not null
        && Path == other.Path
        && Namespace == other.Namespace
        && ClassName == other.ClassName
        && Content == other.Content
        && ArrayEquality.Equal(Members, other.Members)
        && ArrayEquality.Equal(Parts, other.Parts)
        && ArrayEquality.Equal(Uses, other.Uses);

    /// <inheritdoc/>
    public override int GetHashCode() =>
        ArrayEquality.Combine(
            ArrayEquality.Combine(StringComparer.Ordinal.GetHashCode(FullName), ArrayEquality.Hash(Members)),
            ArrayEquality.Combine(ArrayEquality.Hash(Parts), ArrayEquality.Hash(Uses)));
}
