// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Testing;

/// <summary>Keeps what a window reports, in the order it comes, so a test can check one observable against another.</summary>
[DebuggerDisplay("WindowLog: {Reports.Count} reports")]
internal sealed class WindowLog : IDisposable
{
    /// <summary>The subscriptions.</summary>
    private readonly MultipleDisposable _following = new();

    /// <summary>Initializes a new instance of the <see cref="WindowLog"/> class.</summary>
    /// <param name="window">The window to follow.</param>
    internal WindowLog(IPlatformWindow window)
    {
        Follow(nameof(IPlatformWindow.Exposed), window.Exposed);
        Follow(nameof(IPlatformWindow.Resized), window.Resized);
        Follow(nameof(IPlatformWindow.CloseRequested), window.CloseRequested);
        Follow(nameof(IPlatformWindow.StateChanged), window.StateChanged);
        Follow(nameof(IPlatformWindow.Reconnected), window.Reconnected);
        Follow(nameof(IPlatformWindow.DisplaysChanged), window.DisplaysChanged);
        Follow(nameof(IPlatformWindow.KeyDown), window.KeyDown);
        Follow(nameof(IPlatformWindow.KeyUp), window.KeyUp);
        Follow(nameof(IPlatformWindow.TextInput), window.TextInput);
        Follow(nameof(IPlatformWindow.PointerDown), window.PointerDown);
        Follow(nameof(IPlatformWindow.PointerUp), window.PointerUp);
        Follow(nameof(IPlatformWindow.PointerMoved), window.PointerMoved);
        Follow(nameof(IPlatformWindow.PointerCancelled), window.PointerCancelled);
        Follow(nameof(IPlatformWindow.PointerLeft), window.PointerLeft);
        Follow(nameof(IPlatformWindow.Scrolled), window.Scrolled);
        Follow(nameof(IPlatformWindow.SurroundingDeleted), window.SurroundingDeleted);
        Follow(nameof(IPlatformWindow.SurroundingSelected), window.SurroundingSelected);
    }

    /// <summary>Gets what was reported, oldest first.</summary>
    internal List<WindowReport> Reports { get; } = [];

    /// <inheritdoc/>
    public void Dispose() => _following.Dispose();

    /// <summary>Counts what one observable gave.</summary>
    /// <param name="name">The observable's name.</param>
    /// <returns>How many times it spoke.</returns>
    internal int Count(string name) => Reports.Count(report => report.Name == name);

    /// <summary>Keeps what one observable gives.</summary>
    /// <typeparam name="T">The type it gives.</typeparam>
    /// <param name="name">Its name.</param>
    /// <param name="source">The observable.</param>
    private void Follow<T>(string name, IObservable<T> source)
        where T : struct => _following.Add(source.SubscribeSafe(
            value => Reports.Add(new(name, value)),
            static error => throw new InvalidOperationException("A window signal failed.", error)));
}
