// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>Watches what the system tells an app: the person's preferences, sleep and the end of the session.</summary>
public interface ISystemMonitor : IDisposable
{
    /// <summary>Gets the preferences as last read.</summary>
    SystemPreferences Preferences { get; }

    /// <summary>Gets what the system tells the app. A notice may arrive on any thread.</summary>
    IObservable<SystemNotice> Notices { get; }
}
