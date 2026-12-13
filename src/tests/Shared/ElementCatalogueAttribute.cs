// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Asks the test generator to write, into the partial class it marks, every kind of element a library offers that a test can make
/// without arguments, each with its fuzz calls, its null checks, the members a layout can set and a copy of its marker attribute.
/// Derives from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="element">The interface every element implements.</param>
/// <param name="marker">The attribute that marks an element's generated members, copied into each kind that carries it.</param>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class ElementCatalogueAttribute(Type element, Type marker) : Attribute
{
    /// <summary>Gets the interface every element implements.</summary>
    internal Type Element { get; } = element;

    /// <summary>Gets the attribute that marks an element's generated members.</summary>
    internal Type Marker { get; } = marker;
}
