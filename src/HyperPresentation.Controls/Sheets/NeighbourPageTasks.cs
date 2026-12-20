// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Diagnostics;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Finishes the pages prepared around the one shown.</summary>
internal static class NeighbourPageTasks
{
    /// <summary>Tells a run's watchers that it has ended.</summary>
    /// <param name="finished">The run's end marker.</param>
    internal static void Finish(ReplaySignal<RxVoid> finished)
    {
        finished.OnNext(RxVoid.Default);
        finished.OnCompleted();
    }

    /// <summary>Notes a failed run, which is not worth a failure the reader would see.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="page">The page the run was for.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>A signal that ends, or fails with the same error when it is one that must not be hidden.</returns>
    internal static IObservable<RxVoid> Failed(Exception exception, int page, ILogger logger)
    {
        if (exception is OutOfMemoryException or AccessViolationException)
        {
            return new ImmediateThrowSignal<RxVoid>(exception);
        }

        // A damaged page is drawn, and reported, when the reader reaches it.
        LogMessages.CarriedOn(logger, exception, $"Neighbour preparation failed for page {page}.");
        return ImmutableEmptySignal<RxVoid>.Instance;
    }
}
