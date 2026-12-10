// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>A scope for fuzzed calls that need nothing beyond their generated values.</summary>
internal sealed class PlainScope : IFuzzScope
{
    /// <inheritdoc/>
    public object? Resolve(object? argument) => argument;

    /// <inheritdoc/>
    public void Dispose()
    {
    }
}
