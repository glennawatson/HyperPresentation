// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Hears macOS: sleep and waking from the workspace's notifications, changed displays, language and power mode from AppKit's and
/// Foundation's, the quit event and log out as the application's delegate, and a change of appearance by looking each pump. It is used
/// on the main thread. macOS has no system wide text size, so the text scale stays 1.
/// </summary>
[DebuggerDisplay("CocoaSystemMonitor: {Preferences}")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaSystemMonitor : ISystemMonitor
{
    /// <summary>Holds what was last read and sends the notices.</summary>
    private readonly SystemNotices _notices;

    /// <summary>The application object.</summary>
    private readonly ObjectiveCObject _application;

    /// <summary>Runs when the displays change.</summary>
    private readonly Action _displaysChanged;

    /// <summary>The object AppKit calls, once watching has started.</summary>
    private CocoaSystemObserver? _observer;

    /// <summary>The application's delegate this monitor is registered with, or <see langword="null"/> when the app has a delegate of its own.</summary>
    private CocoaApplicationDelegate? _delegate;

    /// <summary>The appearance the preferences were last read with.</summary>
    private ObjectiveCObject _appearance;

    /// <summary>Initializes a new instance of the <see cref="CocoaSystemMonitor"/> class, which hears nothing until it watches.</summary>
    /// <param name="application">The application object.</param>
    /// <param name="displaysChanged">Runs when a display is added, removed or rearranged.</param>
    public CocoaSystemMonitor(ObjectiveCObject application, Action displaysChanged)
    {
        ArgumentNullException.ThrowIfNull(displaysChanged);
        _application = application;
        _displaysChanged = displaysChanged;
        _appearance = ObjectiveCMessages.Send(application, CocoaSelectors.EffectiveAppearance);
        _notices = new(ReadPreferences());
    }

    /// <inheritdoc/>
    public SystemPreferences Preferences => _notices.Preferences;

    /// <inheritdoc/>
    public IObservable<SystemPreferences> PreferencesChanged => _notices.PreferencesChanged;

    /// <inheritdoc/>
    public IObservable<SystemNotice> Suspending => _notices.Suspending;

    /// <inheritdoc/>
    public IObservable<RxVoid> Resumed => _notices.Resumed;

    /// <inheritdoc/>
    public IObservable<SystemNotice> SessionEnding => _notices.SessionEnding;

    /// <summary>Starts hearing the system. Only the first call does anything.</summary>
    /// <param name="holds">Gives objects back.</param>
    /// <returns>This monitor.</returns>
    public CocoaSystemMonitor Watch(IObjectiveCHolds holds)
    {
        if (_observer is not null)
        {
            return this;
        }

        _observer = new(holds, this);

        // The application's delegate asks this monitor's app about ending the session, when the quit comes from the Dock or log out.
        _delegate = CocoaApplicationDelegate.Install(_application);
        _delegate?.AddMonitor(this);
        return this;
    }

    /// <summary>Reads the preferences again when the appearance changed since the last look.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Follow()
    {
        var appearance = ObjectiveCMessages.Send(_application, CocoaSelectors.EffectiveAppearance);
        if (appearance == _appearance)
        {
            return;
        }

        _appearance = appearance;
        Refresh();
    }

    /// <summary>Reads the preferences again, and sends a notice when they differ.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Refresh() => _notices.Update(ReadPreferences());

    /// <summary>Passes on that the displays changed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void DisplaysChanged() => _displaysChanged();

    /// <summary>Passes on that the computer is about to sleep.</summary>
    public void Suspend() => _ = _notices.Suspend(null);

    /// <summary>Passes on that the computer woke.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Resume() => _notices.Resume();

    /// <summary>Passes on that the system wants the app to end.</summary>
    /// <returns>The notice, which holds the app's answer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public SystemNotice EndSession() => _notices.EndSession(null);

    /// <inheritdoc/>
    public void Dispose()
    {
        _delegate?.RemoveMonitor(this);
        _observer?.Dispose();
        _notices.Dispose();
    }

    /// <summary>Reads the preferences from AppKit and Foundation.</summary>
    /// <returns>The preferences.</returns>
    private SystemPreferences ReadPreferences()
    {
        using var pool = AutoreleasePoolScope.Push();
        var workspace = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSWorkspace"u8).AsObject, CocoaSelectors.SharedWorkspace);
        var process = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSProcessInfo"u8).AsObject, CocoaSelectors.ProcessInfo);
        var languages = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSLocale"u8).AsObject, CocoaSelectors.PreferredLanguages);
        var appearance = ObjectiveCMessages.Send(_application, CocoaSelectors.EffectiveAppearance);
        var name = FoundationStrings.Read(ObjectiveCMessages.Send(appearance, CocoaSelectors.Name));
        return new(
            name.Contains("Dark", StringComparison.Ordinal) ? SystemTheme.Dark : SystemTheme.Light,
            ObjectiveCMessages.SendBoolean(workspace, CocoaSelectors.IncreaseContrast),
            ObjectiveCMessages.SendBoolean(workspace, CocoaSelectors.ReduceMotion),
            1,
            FoundationStrings.Read(ObjectiveCMessages.Send(languages, CocoaSelectors.FirstObject)),
            ObjectiveCMessages.SendBoolean(process, CocoaSelectors.IsLowPowerModeEnabled));
    }
}
