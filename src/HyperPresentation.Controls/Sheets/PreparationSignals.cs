// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Ties the preparing of a sheet to what can cut it short.</summary>
public static class PreparationSignals
{
    /// <summary>Stops a preparation when a token is cancelled, and fails it with the cancellation, so work cut short is not taken for work done.</summary>
    /// <typeparam name="T">The type of value the preparation gives.</typeparam>
    /// <param name="preparation">The preparation.</param>
    /// <param name="cancellationToken">Cuts it short.</param>
    /// <returns>The preparation, which fails with <see cref="OperationCanceledException"/> when it is cut short.</returns>
    public static IObservable<T> StopWith<T>(IObservable<T> preparation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(preparation);
        return new ChainSignal<T>(
            TakeUntilSignal<T, T>.CreateWithCancellation(preparation, cancellationToken),
            new DeferSignal<T>(() => cancellationToken.IsCancellationRequested
                ? new ImmediateThrowSignal<T>(new OperationCanceledException(cancellationToken))
                : ImmutableEmptySignal<T>.Instance));
    }
}
