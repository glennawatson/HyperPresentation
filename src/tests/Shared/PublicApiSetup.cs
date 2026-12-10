// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;

namespace HyperPresentation.Testing;

/// <summary>A library to fuzz through <see cref="PublicApiFuzz"/>, and what its test project knows about fuzzing it.</summary>
/// <param name="Library">The library whose public API is fuzzed.</param>
/// <param name="Buildable">The assemblies whose types may be built from their constructors to make arguments.</param>
/// <param name="Values">
/// The test project's own values for a type, given the constructor depth left, or <see langword="null"/> to fall back to the plain .NET
/// values and the type's constructor.
/// </param>
/// <param name="OwnedElsewhere">Tells whether a whole type is fuzzed by a test of its own, such as an element by the element test.</param>
/// <param name="SuppliedElsewhere">The parameter types only another test supplies; a member that takes one is fuzzed through that test.</param>
/// <param name="Explained">The members left to their own tests, filed as <c>Type.Member</c>, each with the test that fuzzes it and why.</param>
/// <param name="FuzzedElsewhere">The types other tests fuzz, each with the test that does and how.</param>
/// <param name="Open">Opens what one call needs, such as a frame to draw into, and fills in the placeholders it stands for.</param>
internal sealed record PublicApiSetup(
    Assembly Library,
    IReadOnlyList<Assembly> Buildable,
    Func<Type, int, Gen<object?>?> Values,
    Func<Type, bool> OwnedElsewhere,
    IReadOnlyList<Type> SuppliedElsewhere,
    IReadOnlyDictionary<string, string> Explained,
    IReadOnlyDictionary<Type, string> FuzzedElsewhere,
    Func<IFuzzScope> Open);
