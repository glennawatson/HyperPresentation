// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Leaves a type to the test named in the reason, or, on a native ledger class, gives the reason a native type is not fuzzed. The
/// generated list of stale types catches one the library no longer exports. Derives from <see cref="Attribute"/>, which the compiler
/// requires.
/// </summary>
/// <param name="type">The type; an open generic type stands for every use of it.</param>
/// <param name="reason">The test that fuzzes or drives it and how.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzedElsewhereAttribute(Type type, string reason) : Attribute
{
    /// <summary>Gets the type.</summary>
    internal Type Type { get; } = type;

    /// <summary>Gets the test that fuzzes or drives it and how.</summary>
    internal string Reason { get; } = reason;
}
