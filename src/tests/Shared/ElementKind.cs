// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Testing;

/// <summary>One kind of element a test can make without arguments, with what the generator read about it.</summary>
/// <param name="Name">The type's name.</param>
/// <param name="DocumentationId">The type's documentation id.</param>
/// <param name="Make">Makes an element of the kind.</param>
/// <param name="Calls">Gets random calls of its public setters and methods.</param>
/// <param name="EdgeCalls">Gets calls that put each argument of each member through its edge values.</param>
/// <param name="NullChecks">The checks of its text and list properties that do not take null.</param>
/// <param name="Members">The members a layout can set, bind or wire, by name.</param>
/// <param name="Marker">A copy of the attribute that marks its generated members, or <see langword="null"/>.</param>
internal sealed record ElementKind(
    string Name,
    string DocumentationId,
    Func<IElement> Make,
    Gen<ElementCall> Calls,
    Func<IEnumerable<ElementCall>> EdgeCalls,
    ElementNullCheck[] NullChecks,
    LayoutMember[] Members,
    GeneratedElementAttribute? Marker)
{
    /// <inheritdoc/>
    public override string ToString() => Name;

    /// <summary>Gets whether an element of the kind is of a type, such as a panel.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns><see langword="true"/> when it is.</returns>
    internal bool Is<T>()
    {
        using var element = Make();
        return element is T;
    }
}
