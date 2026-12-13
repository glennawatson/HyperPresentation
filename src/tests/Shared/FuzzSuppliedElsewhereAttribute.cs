// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Names a parameter type only another test supplies, such as an element tree. A member that takes a value assignable to it is a
/// step of that test's work, so it is fuzzed there. Derives from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="type">The type.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzSuppliedElsewhereAttribute(Type type) : Attribute
{
    /// <summary>Gets the type.</summary>
    internal Type Type { get; } = type;
}
