// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that ending a signal tells its subscribers before letting them go.</summary>
public sealed class SignalCompletionMixinsTests
{
    /// <summary>Every subscriber hears the end once, and the signal is disposed.</summary>
    /// <returns>The running test.</returns>
    [Test]
    public async Task CompleteAndDispose_TellsEverySubscriberOnce()
    {
        var signal = new Signal<int>();
        var ended = 0;
        using var first = signal.SubscribeSafe(static _ => { }, static _ => { }, () => ended++);
        using var second = signal.SubscribeSafe(static _ => { }, static _ => { }, () => ended++);

        signal.CompleteAndDispose();
        signal.CompleteAndDispose();

        const int Subscribers = 2;
        await Assert.That(ended).IsEqualTo(Subscribers);
        await Assert.That(signal.IsDisposed).IsTrue();
        await Assert.That(signal.HasObservers).IsFalse();
    }

    /// <summary>A signal that was disposed without completing is left as it is.</summary>
    /// <returns>The running test.</returns>
    [Test]
    public async Task CompleteAndDispose_DisposedSignal_IsLeftAlone()
    {
        var signal = new Signal<int>();
        signal.Dispose();

        await Assert.That(signal.CompleteAndDispose).ThrowsNothing();
    }

    /// <summary>No signal is a mistake by the caller.</summary>
    /// <returns>The running test.</returns>
    [Test]
    public async Task CompleteAndDispose_Null_Throws() =>
        await Assert.That(static () => ((ISignal<int>)null!).CompleteAndDispose()).Throws<ArgumentNullException>();
}
