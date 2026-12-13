// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Names the disposable class each generated call opens first and disposes last, such as a frame to draw into. A generator of
/// <c>Func&lt;TScope, T&gt;</c> then supplies values of <c>T</c> made from it. Derives from <see cref="Attribute"/>, which the compiler
/// requires.
/// </summary>
/// <param name="scope">The class, which has a public constructor without parameters.</param>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class FuzzScopeAttribute(Type scope) : Attribute
{
    /// <summary>Gets the class.</summary>
    internal Type Scope { get; } = scope;
}
