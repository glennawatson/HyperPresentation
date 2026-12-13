// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Testing;

/// <summary>Makes the generated calls of a library's public API, letting only a documented refusal of the arguments pass.</summary>
internal static class FuzzCalls
{
    /// <summary>Makes a sample of generated calls and counts them.</summary>
    /// <param name="calls">The generated calls.</param>
    /// <returns>The calls made, which a test checks reached the iterations asked for.</returns>
    internal static int Sample(Gen<FuzzCall> calls)
    {
        ArgumentNullException.ThrowIfNull(calls);
        var made = 0;
        calls.Sample(
            call =>
            {
                _ = Interlocked.Increment(ref made);
                Refusals.Allow(call.Run);
            },
            iter: FuzzCounts.Iterations);
        return made;
    }
}
