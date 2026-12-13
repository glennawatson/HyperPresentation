// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Names a class whose static CsCheck generators, and methods marked with <c>EdgeValuesAttribute</c>, the test generator
/// draws values from: each <c>Gen&lt;T&gt;</c> property or field supplies values of <c>T</c>. The marked class's own generators come
/// first, then each named class in order, then <see cref="FuzzValues"/>. Derives from <see cref="Attribute"/>, which the compiler
/// requires.
/// </summary>
/// <param name="source">The class.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzValuesFromAttribute(Type source) : Attribute
{
    /// <summary>Gets the class.</summary>
    internal Type Source { get; } = source;
}
