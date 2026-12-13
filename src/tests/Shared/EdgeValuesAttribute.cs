// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Marks a static method without parameters that returns a fresh array of a type's edge values, the most typical one last, for the
/// element test's sweeps. Derives from <see cref="Attribute"/>, which the compiler requires.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class EdgeValuesAttribute : Attribute;
