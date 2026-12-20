// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Testing;

/// <summary>One thing a window reported.</summary>
/// <param name="Name">The name of the observable that gave it.</param>
/// <param name="Value">What it gave.</param>
[DebuggerDisplay("{Name}: {Value}")]
internal sealed record WindowReport(string Name, object Value)
{
    /// <summary>Gets what was given as its own type.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns>The value.</returns>
    internal T As<T>() => (T)Value;
}
