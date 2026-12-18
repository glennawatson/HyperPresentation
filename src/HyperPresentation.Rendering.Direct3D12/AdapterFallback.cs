// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>Tries the GPU first and Windows' software rasteriser second.</summary>
/// <remarks>Internal so the tests can take both paths with stand-ins on a machine whose first adapter always works.</remarks>
internal static class AdapterFallback
{
    /// <summary>Makes an attempt on the hardware adapter, and on the software one when that fails.</summary>
    /// <typeparam name="TState">The type of thing being made.</typeparam>
    /// <param name="state">What the attempt works on.</param>
    /// <param name="attempt">The attempt, which is told whether to use the software adapter and answers whether it worked.</param>
    /// <returns><see langword="true"/> when either attempt worked.</returns>
    internal static bool TryEither<TState>(TState state, Func<TState, bool, bool> attempt) => attempt(state, false) || attempt(state, true);
}
