// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Windowing.Windows;

/// <summary>One thing the system told the app.</summary>
[DebuggerDisplay("SystemNotice: {Kind}")]
public sealed class SystemNotice
{
    /// <summary>What waits for the app's answer, until it has been told.</summary>
    private Action<SystemNotice>? _answered;

    /// <summary>Initializes a new instance of the <see cref="SystemNotice"/> class.</summary>
    /// <param name="kind">What happened.</param>
    /// <param name="preferences">The preferences at the time.</param>
    /// <param name="answered">Called once when the app has had its say, or <see langword="null"/> when nothing waits.</param>
    public SystemNotice(SystemNoticeKind kind, SystemPreferences preferences, Action<SystemNotice>? answered)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        Kind = kind;
        Preferences = preferences;
        _answered = answered;
    }

    /// <summary>Gets what happened.</summary>
    public SystemNoticeKind Kind { get; }

    /// <summary>Gets the preferences at the time.</summary>
    public SystemPreferences Preferences { get; }

    /// <summary>Gets or sets a value indicating whether the app asks the session not to end. Only <see cref="SystemNoticeKind.SessionEnding"/> reads it.</summary>
    public bool Cancel { get; set; }

    /// <summary>Tells the system the app has had its say. Only the first call does anything.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Answer() => Interlocked.Exchange(ref _answered, null)?.Invoke(this);
}
