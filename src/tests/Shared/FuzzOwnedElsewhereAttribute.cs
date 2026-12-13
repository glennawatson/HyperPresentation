// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Leaves every type assignable to a type to a test of its own, such as every element to the element test. Derives from
/// <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="type">The type.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzOwnedElsewhereAttribute(Type type) : Attribute
{
    /// <summary>Gets the type.</summary>
    internal Type Type { get; } = type;
}
