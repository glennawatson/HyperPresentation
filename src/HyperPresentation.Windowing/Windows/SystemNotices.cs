// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Holds the preferences last read and sends notices, for an <see cref="ISystemMonitor"/> to build on.</summary>
[DebuggerDisplay("SystemNotices: {Preferences}")]
public sealed class SystemNotices : ISystemMonitor
{
    /// <summary>Sends the notices.</summary>
    private readonly Signal<SystemNotice> _notices = new();

    /// <summary>Guards the preferences, which are read and written on different threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The preferences as last read.</summary>
    private SystemPreferences _preferences;

    /// <summary>Whether no more notices are sent.</summary>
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
    public IObservable<SystemNotice> Notices => _notices;

    /// <summary>Takes newly read preferences, and sends <see cref="SystemNoticeKind.PreferencesChanged"/> when they differ.</summary>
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

        _notices.OnNext(new(SystemNoticeKind.PreferencesChanged, preferences, null));
    }

    /// <summary>Sends a notice.</summary>
    /// <param name="kind">What happened.</param>
    /// <param name="answered">Called when the app answers, or <see langword="null"/>.</param>
    /// <returns>The notice, whose <see cref="SystemNotice.Cancel"/> holds the answer of subscribers that ran during the call.</returns>
    public SystemNotice Raise(SystemNoticeKind kind, Action<SystemNotice>? answered)
    {
        var notice = new SystemNotice(kind, Preferences, answered);
        if (!Volatile.Read(ref _disposed))
        {
            _notices.OnNext(notice);
        }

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

        _notices.OnCompleted();
        _notices.Dispose();
    }
}
