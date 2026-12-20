// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.App.Lifecycle;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures what a window does with the news of its states, its displays and the system.</summary>
public class WindowSignalBenchmarks
{
    /// <summary>The window's side.</summary>
    private const int Side = 200;

    /// <summary>The window the news arrives at.</summary>
    private FakeWindow _window = null!;

    /// <summary>The system's notices.</summary>
    private SystemNotices _system = null!;

    /// <summary>The window's controls.</summary>
    private UiWindow _ui = null!;

    /// <summary>What an app hears of the window, passed on from its signals.</summary>
    private AppSignals _signals = null!;

    /// <summary>A second window whose own thread is not the benchmark's.</summary>
    private UiWindow _elsewhere = null!;

    /// <summary>The second window's system.</summary>
    private SystemNotices _elsewhereSystem = null!;

    /// <summary>What has been heard.</summary>
    private int _heard;

    /// <summary>Which theme is reported next.</summary>
    private bool _dark;

    /// <summary>Makes the windows and follows their signals.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _window = new(Side, Side);
        _system = new(SystemPreferences.Unknown);
        _window.Monitor = _system;
        _ui = UiWindow.Attach(_window, new Column(), new("Signals", 0, 0));
        _ = _ui.HiddenChanged.SubscribeSafe(_ => _heard++);
        _ = _ui.DisplaysChanged.SubscribeSafe(_ => _heard++);
        _ = _ui.PreferencesChanged.SubscribeSafe(_ => _heard++);
        _ = _ui.SessionEnding.SubscribeSafe(_ => _heard++);
        _ = _window.KeyDown.SubscribeSafe(_ => _heard++);
        _ = _window.PointerMoved.SubscribeSafe(_ => _heard++);
        _ = _window.Resized.SubscribeSafe(_ => _heard++);
        _signals = new();
        _ = _signals.HiddenChanged.SubscribeSafe(_ => _heard++);
        _ = _signals.DisplaysChanged.SubscribeSafe(_ => _heard++);
        _ = _signals.PreferencesChanged.SubscribeSafe(_ => _heard++);
        _ = _signals.SessionEnding.SubscribeSafe(_ => _heard++);
        _signals.Watch(_ui);

        _elsewhereSystem = new(SystemPreferences.Unknown);
        var thread = new Thread(() =>
        {
            var window = new FakeWindow(Side, Side) { Monitor = _elsewhereSystem };
            _elsewhere = UiWindow.Attach(window, new Column(), new("Elsewhere", 0, 0));
        });
        thread.Start();
        thread.Join();
        _ = _elsewhere.Resumed.SubscribeSafe(_ => _heard++);
    }

    /// <summary>Releases the windows.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _signals.Dispose();
        _ui.Dispose();
        _system.Dispose();
        _elsewhereSystem.Dispose();
    }

    /// <summary>The window is hidden and shown again.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int HiddenAndShown()
    {
        _window.StateChanged.OnNext(WindowStates.Hidden);
        _window.StateChanged.OnNext(WindowStates.None);
        return _heard;
    }

    /// <summary>The pointer moves, which only the stream of moves passes on.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int PointerMoved()
    {
        _window.PointerMoved.OnNext(new(_heard & 1, 0, PointerButtons.None, KeyModifiers.None));
        return _heard;
    }

    /// <summary>The displays change.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int DisplaysChanged()
    {
        _window.DisplaysChanged.OnNext(default);
        return _heard;
    }

    /// <summary>The system reports the preferences it already had, as most setting signals do.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int UnchangedPreferences()
    {
        _system.Update(_system.Preferences);
        return _heard;
    }

    /// <summary>The system reports another theme.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int ChangedPreferences()
    {
        _dark = !_dark;
        _system.Update(SystemPreferences.Unknown with { Theme = _dark ? SystemTheme.Dark : SystemTheme.Light });
        return _heard;
    }

    /// <summary>The session asks the app to end.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int SessionEnding()
    {
        _ = _system.EndSession(null);
        return _heard;
    }

    /// <summary>A notice arrives on another thread, as the Linux monitor's do, and the window thread takes it.</summary>
    /// <returns>What has been heard.</returns>
    [Benchmark]
    public int NoticeFromAnotherThread()
    {
        _elsewhereSystem.Resume();
        _ = _elsewhere.Context.Drain();
        return _heard;
    }
}
