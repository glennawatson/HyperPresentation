// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Hears what the operating system tells the app. Its observables may publish on any thread.</summary>
public interface ISystemMonitor : IDisposable
{
    /// <summary>Gets the preferences as last read.</summary>
    SystemPreferences Preferences { get; }

    /// <summary>Gets the person's preferences each time they change: theme, contrast, motion, text size, language or power saving.</summary>
    IObservable<SystemPreferences> PreferencesChanged { get; }

    /// <summary>Gets each time the computer is about to sleep or hibernate.</summary>
    IObservable<SystemNotice> Suspending { get; }

    /// <summary>Gets each time the computer wakes.</summary>
    IObservable<RxVoid> Resumed { get; }

    /// <summary>
    /// Gets each time the system wants the app to end, because the person is logging out, the computer is shutting down or the system sent a
    /// quit event. Set <see cref="SystemNotice.Cancel"/> to ask it not to.
    /// </summary>
    IObservable<SystemNotice> SessionEnding { get; }
}
