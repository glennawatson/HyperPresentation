// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.App.Lifecycle;

/// <summary>
/// What an app hears about its window and the system, which can be subscribed to before any window is open. The generated app class
/// holds one and watches the window it opens. Everything signals on the window thread.
/// </summary>
[DebuggerDisplay("AppSignals: {Preferences}")]
public sealed partial class AppSignals : IDisposable
{
    /// <summary>Gets a signal of the window becoming hidden, as when it is minimized, and being seen again.</summary>
    public partial IObservable<bool> HiddenChanged { get; }

    /// <summary>Gets a signal of a display being added, removed or rearranged.</summary>
    public partial IObservable<RxVoid> DisplaysChanged { get; }

    /// <summary>Gets a signal of the system preferences changing: theme, contrast, motion, text size, language or power saving.</summary>
    public partial IObservable<SystemPreferences> PreferencesChanged { get; }

    /// <summary>Gets a signal that the computer is about to sleep or hibernate.</summary>
    public partial IObservable<SystemNotice> Suspending { get; }

    /// <summary>Gets a signal that the computer woke.</summary>
    public partial IObservable<RxVoid> Resumed { get; }

    /// <summary>Gets a signal of a log out, shut down or quit event. Set <see cref="SystemNotice.Cancel"/> to ask the session not to end.</summary>
    public partial IObservable<SystemNotice> SessionEnding { get; }

    /// <summary>Gets the system preferences as last heard.</summary>
    public SystemPreferences Preferences { get; private set; } = SystemPreferences.Unknown;

    /// <summary>Passes on what a window hears, until the window closes.</summary>
    /// <param name="window">The window.</param>
    public void Watch(UiWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        Preferences = window.Preferences;

        // The window completes its signals as it closes, which ends these subscriptions.
        _ = window.HiddenChanged.SubscribeSafe(_hiddenChanged.OnNext, _hiddenChanged.OnError);
        _ = window.DisplaysChanged.SubscribeSafe(_displaysChanged.OnNext, _displaysChanged.OnError);
        _ = window.PreferencesChanged.SubscribeSafe(Keep, _preferencesChanged.OnError);
        _ = window.Suspending.SubscribeSafe(_suspending.OnNext, _suspending.OnError);
        _ = window.Resumed.SubscribeSafe(_resumed.OnNext, _resumed.OnError);
        _ = window.SessionEnding.SubscribeSafe(_sessionEnding.OnNext, _sessionEnding.OnError);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => CompleteObservables();

    /// <summary>Keeps changed preferences and passes them on.</summary>
    /// <param name="preferences">The preferences.</param>
    private void Keep(SystemPreferences preferences)
    {
        Preferences = preferences;
        _preferencesChanged.OnNext(preferences);
    }
}
