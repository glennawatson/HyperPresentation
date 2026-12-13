// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Names another library whose types the test generator may build from their constructors to make arguments, besides the library
/// under test. Derives from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
/// <param name="marker">A type of the library.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzBuildFromAttribute(Type marker) : Attribute
{
    /// <summary>Gets a type of the library.</summary>
    internal Type Marker { get; } = marker;
}
