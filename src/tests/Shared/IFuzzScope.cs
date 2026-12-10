// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>What one fuzzed call needs, such as a frame to draw into, kept for the length of the call.</summary>
internal interface IFuzzScope : IDisposable
{
    /// <summary>Gives the value to pass for a generated one, filling in a placeholder the scope stands for.</summary>
    /// <param name="argument">The generated value.</param>
    /// <returns>The value to pass.</returns>
    object? Resolve(object? argument);
}
