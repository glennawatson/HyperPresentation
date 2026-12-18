// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.App.Lifecycle;

/// <summary>
/// What an app hears about its window and the system, which can be subscribed to before any window is open. The generated app class
/// holds one and watches the window it opens. Everything signals on the window thread.
/// </summary>
[DebuggerDisplay("AppSignals: {Preferences}")]
public sealed class AppSignals : IDisposable
{
    /// <summary>Signals a window becoming hidden or being seen again.</summary>
    private readonly Signal<bool> _hiddenChanged = new();

    /// <summary>Signals a display being added, removed or rearranged.</summary>
    private readonly Signal<RxVoid> _displaysChanged = new();

    /// <summary>Signals changed preferences.</summary>
    private readonly Signal<SystemPreferences> _preferencesChanged = new();

    /// <summary>Signals that the computer is about to sleep.</summary>
    private readonly Signal<SystemNotice> _suspending = new();

    /// <summary>Signals that the computer woke.</summary>
    private readonly Signal<SystemNotice> _resumed = new();

    /// <summary>Signals that the session wants the app to end.</summary>
    private readonly Signal<SystemNotice> _sessionEnding = new();

    /// <summary>Gets a signal of the window becoming hidden, as when it is minimized, and being seen again.</summary>
    public IObservable<bool> HiddenChanged => _hiddenChanged;

    /// <summary>Gets a signal of a display being added, removed or rearranged.</summary>
    public IObservable<RxVoid> DisplaysChanged => _displaysChanged;

    /// <summary>Gets a signal of the system preferences changing: theme, contrast, motion, text size, language or power saving.</summary>
    public IObservable<SystemPreferences> PreferencesChanged => _preferencesChanged;

    /// <summary>Gets a signal that the computer is about to sleep or hibernate.</summary>
    public IObservable<SystemNotice> Suspending => _suspending;

    /// <summary>Gets a signal that the computer woke.</summary>
    public IObservable<SystemNotice> Resumed => _resumed;

    /// <summary>Gets a signal of a log out, shut down or quit event. Set <see cref="SystemNotice.Cancel"/> to ask the session not to end.</summary>
    public IObservable<SystemNotice> SessionEnding => _sessionEnding;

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
        _ = window.SystemNotices.SubscribeSafe(Hear, _sessionEnding.OnError);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _hiddenChanged.Dispose();
        _displaysChanged.Dispose();
        _preferencesChanged.Dispose();
        _suspending.Dispose();
        _resumed.Dispose();
        _sessionEnding.Dispose();
    }

    /// <summary>Passes a notice to the signal of its kind.</summary>
    /// <param name="notice">The notice.</param>
    private void Hear(SystemNotice notice)
    {
        switch (notice.Kind)
        {
            case SystemNoticeKind.PreferencesChanged:
            {
                Preferences = notice.Preferences;
                _preferencesChanged.OnNext(notice.Preferences);
                break;
            }

            case SystemNoticeKind.Suspending:
            {
                _suspending.OnNext(notice);
                break;
            }

            case SystemNoticeKind.Resumed:
            {
                _resumed.OnNext(notice);
                break;
            }

            default:
            {
                _sessionEnding.OnNext(notice);
                break;
            }
        }
    }
}
