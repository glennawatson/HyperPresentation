// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The files and links macOS asks the application to open: from Finder, the Dock icon, <c>open</c> and other apps. They can arrive before the app
/// listens, so each batch is kept until the first subscriber has had it. It is used on the main thread.
/// </summary>
/// <remarks>Source: NSApplicationDelegate application:openURLs:.</remarks>
[DebuggerDisplay("CocoaOpenedItems: {_waiting.Count} waiting, {_observers.Count} listening")]
internal sealed class CocoaOpenedItems : IObservable<string[]>
{
    /// <summary>The batches that came before any subscriber.</summary>
    private readonly List<string[]> _waiting = [];

    /// <summary>The subscribers.</summary>
    private readonly List<IObserver<string[]>> _observers = [];

    /// <summary>Whether a subscriber has been given the waiting batches.</summary>
    private bool _heard;

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<string[]> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        _observers.Add(observer);
        _heard = true;
        foreach (var batch in _waiting)
        {
            observer.OnNext(batch);
        }

        _waiting.Clear();
        return new Subscription(_observers, observer);
    }

    /// <summary>Tells the subscribers of a batch, or keeps it for the first subscriber.</summary>
    /// <param name="items">The paths of the files and the text of the links.</param>
    internal void Add(string[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Length == 0)
        {
            return;
        }

        if (!_heard)
        {
            _waiting.Add(items);
            return;
        }

        foreach (var observer in _observers.ToArray())
        {
            observer.OnNext(items);
        }
    }

    /// <summary>One subscriber's place in the list, which ends the subscription when disposed.</summary>
    /// <param name="Observers">The subscribers.</param>
    /// <param name="Observer">The subscriber.</param>
    private sealed record Subscription(List<IObserver<string[]>> Observers, IObserver<string[]> Observer) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => _ = Observers.Remove(Observer);
    }
}
