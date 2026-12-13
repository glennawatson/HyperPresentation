// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Asks the test generator to write, into the partial class it marks, calls of every public member of a library: every public static
/// method of its static classes and every public member of the values it can make, with the members and types left unfuzzed. Derives
/// from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="library">A type of the library to fuzz.</param>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class FuzzPublicApiAttribute(Type library) : Attribute
{
    /// <summary>Gets a type of the library to fuzz.</summary>
    internal Type Library { get; } = library;
}
