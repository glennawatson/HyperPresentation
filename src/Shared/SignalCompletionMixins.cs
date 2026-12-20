// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Shared;

/// <summary>Ends signals whose owner is done with them.</summary>
internal static class SignalCompletionMixins
{
    /// <summary>Tells a signal's subscribers it has ended, then disposes it. One that is disposed already is left alone.</summary>
    /// <typeparam name="T">The type of value the signal gives.</typeparam>
    /// <param name="signal">The signal.</param>
    [SuppressMessage("Modernization", "SST1703:Use an extension block member", Justification = "CA2213 cannot see a field being disposed inside an extension block.")]
    internal static void CompleteAndDispose<T>(this ISignal<T> signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        if (signal.IsDisposed)
        {
            return;
        }

        // Disposing only lets the subscribers go, without telling them, and a disposed signal can no longer be completed.
        signal.OnCompleted();
        signal.Dispose();
    }
}
