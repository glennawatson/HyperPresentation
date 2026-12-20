// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Holds the preferences last read and signals what the system says, for an <see cref="ISystemMonitor"/> to build on.</summary>
[DebuggerDisplay("SystemNotices: {Preferences}")]
public sealed class SystemNotices : ISystemMonitor
{
    /// <summary>Signals changed preferences.</summary>
    private readonly Signal<SystemPreferences> _preferencesChanged = new();

    /// <summary>Signals that the computer is about to sleep.</summary>
    private readonly Signal<SystemNotice> _suspending = new();

    /// <summary>Signals that the computer woke.</summary>
    private readonly Signal<RxVoid> _resumed = new();

    /// <summary>Signals that the system wants the app to end.</summary>
    private readonly Signal<SystemNotice> _sessionEnding = new();

    /// <summary>Guards the preferences, which are read and written on different threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The preferences as last read.</summary>
    private SystemPreferences _preferences;

    /// <summary>Whether the monitor is closed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="SystemNotices"/> class.</summary>
    /// <param name="preferences">The preferences to start with.</param>
    public SystemNotices(SystemPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        _preferences = preferences;
    }

    /// <inheritdoc/>
    public SystemPreferences Preferences
    {
        get
        {
            lock (_gate)
            {
                return _preferences;
            }
        }
    }

    /// <inheritdoc/>
    public IObservable<SystemPreferences> PreferencesChanged => _preferencesChanged;

    /// <inheritdoc/>
    public IObservable<SystemNotice> Suspending => _suspending;

    /// <inheritdoc/>
    public IObservable<RxVoid> Resumed => _resumed;

    /// <inheritdoc/>
    public IObservable<SystemNotice> SessionEnding => _sessionEnding;

    /// <summary>Takes newly read preferences, and signals them when they differ.</summary>
    /// <param name="preferences">The preferences.</param>
    public void Update(SystemPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        lock (_gate)
        {
            if (_disposed || _preferences == preferences)
            {
                return;
            }

            _preferences = preferences;
        }

        Raise(_preferencesChanged, preferences);
    }

    /// <summary>Signals that the computer is about to sleep.</summary>
    /// <param name="answered">Called when the app answers, or <see langword="null"/>.</param>
    /// <returns>The notice.</returns>
    public SystemNotice Suspend(Action<SystemNotice>? answered)
    {
        var notice = new SystemNotice(answered);
        Raise(_suspending, notice);
        return notice;
    }

    /// <summary>Signals that the computer woke.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Resume() => Raise(_resumed, RxVoid.Default);

    /// <summary>Signals that the system wants the app to end.</summary>
    /// <param name="answered">Called when the app answers, or <see langword="null"/>.</param>
    /// <returns>The notice, whose <see cref="SystemNotice.Cancel"/> holds the answer of subscribers that ran during the call.</returns>
    public SystemNotice EndSession(Action<SystemNotice>? answered)
    {
        var notice = new SystemNotice(answered);
        Raise(_sessionEnding, notice);
        return notice;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        _preferencesChanged.CompleteAndDispose();
        _suspending.CompleteAndDispose();
        _resumed.CompleteAndDispose();
        _sessionEnding.CompleteAndDispose();
    }

    /// <summary>Raises a signal, unless the monitor is closed.</summary>
    /// <typeparam name="T">The type of value it gives.</typeparam>
    /// <param name="signal">The signal.</param>
    /// <param name="value">The value.</param>
    private void Raise<T>(Signal<T> signal, T value)
    {
        if (Volatile.Read(ref _disposed))
        {
            return;
        }

        signal.OnNext(value);
    }
}
