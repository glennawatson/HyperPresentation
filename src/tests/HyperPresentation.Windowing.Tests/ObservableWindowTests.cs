// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the part of a platform window that is the same on every system.</summary>
public sealed class ObservableWindowTests
{
    /// <summary>Verifies that each signal speaks through the observable of its own name, and no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signals_SpeakThroughTheirOwnObservables()
    {
        using var window = new StubPlatformWindow();
        using var log = new WindowLog(window);
        var signals = window.Speaks;

        signals.Exposed.OnNext(default);
        signals.Resized.OnNext(default);
        signals.CloseRequested.OnNext(default);
        signals.StateChanged.OnNext(default);
        signals.Reconnected.OnNext(default);
        signals.DisplaysChanged.OnNext(default);
        signals.KeyDown.OnNext(default);
        signals.KeyUp.OnNext(default);
        signals.TextInput.OnNext(default);
        signals.PointerDown.OnNext(default);
        signals.PointerUp.OnNext(default);
        signals.PointerMoved.OnNext(default);
        signals.PointerCancelled.OnNext(default);
        signals.PointerLeft.OnNext(default);
        signals.Scrolled.OnNext(default);
        signals.SurroundingDeleted.OnNext(default);
        signals.SurroundingSelected.OnNext(default);

        await Assert.That(string.Join(' ', log.Reports.ConvertAll(static report => report.Name))).IsEqualTo(
            "Exposed Resized CloseRequested StateChanged Reconnected DisplaysChanged KeyDown KeyUp TextInput PointerDown PointerUp PointerMoved "
            + "PointerCancelled PointerLeft Scrolled SurroundingDeleted SurroundingSelected");
    }

    /// <summary>Verifies that disposing the window tells its followers it has ended, once, however often it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_EndsTheObservablesOnce()
    {
        var window = new StubPlatformWindow();
        var ended = 0;
        using var first = window.Exposed.SubscribeSafe(static _ => { }, static error => throw error, () => ended++);
        using var last = window.SurroundingSelected.SubscribeSafe(static _ => { }, static error => throw error, () => ended++);

        window.Dispose();
        window.Dispose();

        await Assert.That(ended).IsEqualTo(1 + 1);
        await Assert.That(window.Speaks.KeyDown.IsDisposed).IsTrue();
    }
}
