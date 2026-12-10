// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>Disposes objects the way tests of disposal need to.</summary>
internal static class Disposal
{
    /// <summary>Disposes an object twice, as a caller that disposes it again would, to check the second call does nothing.</summary>
    /// <param name="disposable">The object.</param>
    internal static void Twice(IDisposable disposable)
    {
        ArgumentNullException.ThrowIfNull(disposable);
        disposable.Dispose();
        disposable.Dispose();
    }
}
