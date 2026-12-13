// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Asks the test generator to write, into the partial class it marks, the public types with code of a library that only works against
/// a native window system, GPU or screen reader service and that the class's <see cref="FuzzedElsewhereAttribute"/> entries give no
/// reason for, and the entries that name no type. A class may list several libraries. Derives from <see cref="Attribute"/>, which the
/// compiler requires.
/// </summary>
/// <param name="library">A type of the library.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class NativeApiLedgerAttribute(Type library) : Attribute
{
    /// <summary>Gets a type of the library.</summary>
    internal Type Library { get; } = library;
}
