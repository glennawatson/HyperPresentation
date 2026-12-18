// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>What the system told the app.</summary>
public enum SystemNoticeKind
{
    /// <summary>The person's preferences changed.</summary>
    PreferencesChanged = 0,

    /// <summary>The computer is about to sleep or hibernate.</summary>
    Suspending = 1,

    /// <summary>The computer woke again.</summary>
    Resumed = 2,

    /// <summary>The system wants the app to end, because the person is logging out, the computer is shutting down or the system sent a quit event.</summary>
    SessionEnding = 3,
}
