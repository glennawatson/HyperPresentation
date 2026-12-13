// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Names a parameter type of element members that no generator is meant to make, such as a service the app supplies, so the
/// generated list of ungenerated types leaves it out. Derives from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="type">The type.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzNotGeneratedAttribute(Type type) : Attribute
{
    /// <summary>Gets the type.</summary>
    internal Type Type { get; } = type;
}
