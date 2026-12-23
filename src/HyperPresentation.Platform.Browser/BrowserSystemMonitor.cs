// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// What the page tells an app of its person's preferences: dark colours, more contrast and less motion. A page is told nothing
/// of sleep or of the session ending, so those never publish.
/// </summary>
[DebuggerDisplay("BrowserSystemMonitor: {Preferences}")]
public sealed partial class BrowserSystemMonitor : ISystemMonitor
{
    /// <summary>Initializes a new instance of the <see cref="BrowserSystemMonitor"/> class.</summary>
    /// <param name="preferences">The preferences as the page reports them now.</param>
    public BrowserSystemMonitor(SystemPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        Preferences = preferences;
    }

    /// <inheritdoc/>
    public SystemPreferences Preferences { get; private set; }

    /// <inheritdoc/>
    public partial IObservable<SystemPreferences> PreferencesChanged { get; }

    /// <inheritdoc/>
    public IObservable<SystemNotice> Suspending => ImmutableNeverSignal<SystemNotice>.Instance;

    /// <inheritdoc/>
    public IObservable<RxVoid> Resumed => ImmutableNeverSignal<RxVoid>.Instance;

    /// <inheritdoc/>
    public IObservable<SystemNotice> SessionEnding => ImmutableNeverSignal<SystemNotice>.Instance;

    /// <summary>Takes the preferences the page now reports, and publishes them when they differ.</summary>
    /// <param name="preferences">The preferences.</param>
    public void Update(SystemPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        if (preferences == Preferences)
        {
            return;
        }

        Preferences = preferences;
        _preferencesChanged.OnNext(preferences);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => CompleteObservables();
}
