// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how Windows messages and preference values are read, and what a window tells of them.</summary>
public sealed class Win32SystemNoticeTests
{
    /// <summary>The WM_QUERYENDSESSION message.</summary>
    private const uint QueryEndSession = 0x0011;

    /// <summary>The WM_SETTINGCHANGE message.</summary>
    private const uint SettingChange = 0x001A;

    /// <summary>The WM_DISPLAYCHANGE message.</summary>
    private const uint DisplayChange = 0x007E;

    /// <summary>The WM_POWERBROADCAST message.</summary>
    private const uint PowerBroadcast = 0x0218;

    /// <summary>The PBT_APMSUSPEND event.</summary>
    private const int Suspend = 0x4;

    /// <summary>The PBT_APMRESUMEAUTOMATIC event.</summary>
    private const int Resume = 0x12;

    /// <summary>The percent of text half as large again.</summary>
    private const uint Larger = 150;

    /// <summary>The most messages of one fuzzed run.</summary>
    private const int MostSent = 8;

    /// <summary>Makes system values from a few of each, so that equal ones happen.</summary>
    private static readonly Gen<Win32PreferenceValues> AnyValues =
        Gen.Select(Gen.Long[-1, 1], Gen.UInt[0, 1], Gen.Bool, Gen.UInt[0, 1], Gen.OneOf(Gen.Const(string.Empty), Gen.Const("en-AU")), Gen.Byte[0, 1])
            .Select(static (light, contrast, animation, scale, locale, status) => new Win32PreferenceValues(light, contrast, animation, scale * Larger, locale, status));

    /// <summary>Verifies the messages that carry the system's news, and that others carry none.</summary>
    /// <param name="message">The message.</param>
    /// <param name="primary">Its first parameter.</param>
    /// <param name="expected">What it tells.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(QueryEndSession, 0, Win32SystemMessage.SessionEnding)]
    [Arguments(SettingChange, 0, Win32SystemMessage.Preferences)]
    [Arguments(0x031AU, 0, Win32SystemMessage.Preferences)]
    [Arguments(0x0320U, 0, Win32SystemMessage.Preferences)]
    [Arguments(DisplayChange, 0, Win32SystemMessage.Displays)]
    [Arguments(PowerBroadcast, Suspend, Win32SystemMessage.Suspending)]
    [Arguments(PowerBroadcast, Resume, Win32SystemMessage.Resumed)]
    [Arguments(PowerBroadcast, 0xA, Win32SystemMessage.Preferences)]
    [Arguments(PowerBroadcast, 0x7, Win32SystemMessage.None)]
    [Arguments(0x000FU, 0, Win32SystemMessage.None)]
    public async Task Read_TellsTheSystemsNews(uint message, int primary, Win32SystemMessage expected) =>
        await Assert.That(Win32SystemMessages.Read(message, (nuint)primary)).IsEqualTo(expected);

    /// <summary>Verifies values read as preferences, whatever they hold.</summary>
    [Test]
    [Category("Fuzz")]
    public void From_ReadsAnyValues() =>
        Gen.Select(Gen.Long[-1, 1], Gen.UInt, Gen.Bool, Gen.UInt[0, Larger], Gen.String, Gen.Byte).Sample(
            static (light, contrast, animation, scale, locale, status) =>
            {
                var read = Win32Preferences.From(new(light, contrast, animation, scale, locale, status));
                var theme = light switch { < 0 => SystemTheme.Unknown, 0 => SystemTheme.Dark, _ => SystemTheme.Light };
                return read.Theme == theme && read.HighContrast == ((contrast & 1) != 0) && read.ReducedMotion != animation
                    && read.TextScale > 0 && read.Locale == locale && read.PowerSaving == (status == 1);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes messages: only the documented ones carry news, whatever their first parameter.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_AnyMessage_TellsOnlyDocumentedNews() =>
        Gen.Select(
            Gen.OneOf(Gen.Const(QueryEndSession), Gen.Const(SettingChange), Gen.Const(DisplayChange), Gen.Const(PowerBroadcast), Gen.UInt),
            Gen.OneOf(Gen.UInt[0, Larger], Gen.UInt)).Sample(
            static (message, primary) =>
            {
                var read = Win32SystemMessages.Read(message, primary);
                return message switch
                {
                    QueryEndSession => read == Win32SystemMessage.SessionEnding,
                    SettingChange or 0x031A or 0x0320 => read == Win32SystemMessage.Preferences,
                    DisplayChange => read == Win32SystemMessage.Displays,
                    PowerBroadcast => read == primary switch
                    {
                        Suspend => Win32SystemMessage.Suspending,
                        Resume => Win32SystemMessage.Resumed,
                        0xA => Win32SystemMessage.Preferences,
                        _ => Win32SystemMessage.None,
                    },
                    _ => read == Win32SystemMessage.None,
                };
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the system's messages sent to a window in any order: each tells its own news once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Window_AnyMessages_TellEachOnce()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var suspended = 0;
        var resumed = 0;
        var ending = 0;
        var displays = 0;
        using var notices = window.SystemMonitor!.Notices.Subscribe(notice =>
        {
            suspended += notice.Kind == SystemNoticeKind.Suspending ? 1 : 0;
            resumed += notice.Kind == SystemNoticeKind.Resumed ? 1 : 0;
            ending += notice.Kind == SystemNoticeKind.SessionEnding ? 1 : 0;
        });
        using var events = window.Events.Subscribe(value => displays += value.Kind == WindowEventKind.DisplaysChanged ? 1 : 0);
        var handle = (nint)window.NativeHandle;

        // The window belongs to this thread, so the messages are sent from it, one run at a time.
        var runs = new List<int[]>();
        Gen.Int[0, 1 + 1 + 1 + 1].Array[0, MostSent].Sample(runs.Add, iter: FuzzCounts.CostlyIterations, threads: 1);
        var wrong = 0;
        foreach (var run in runs)
        {
            int[] before = [suspended, resumed, ending, displays];
            var sent = new int[1 + 1 + 1 + 1];
            foreach (var which in run)
            {
                _ = which switch
                {
                    0 => Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Suspend, 0),
                    1 => Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Resume, 0),
                    1 + 1 => Win32WindowClass.WindowProcedure(handle, QueryEndSession, 0, 0),
                    1 + 1 + 1 => Win32WindowClass.WindowProcedure(handle, DisplayChange, 0, 0),
                    _ => Win32WindowClass.WindowProcedure(handle, SettingChange, 0, 0),
                };
                if (which < sent.Length)
                {
                    sent[which]++;
                }
            }

            int[] told = [suspended - before[0], resumed - before[1], ending - before[1 + 1], displays - before[1 + 1 + 1]];
            wrong += told.SequenceEqual(sent) ? 0 : 1;
        }

        await Assert.That(wrong).IsEqualTo(0);
    }

    /// <summary>Fuzzes values read over earlier preferences: the same ones are kept, and others read as they would fresh.</summary>
    [Test]
    [Category("Fuzz")]
    public void From_OverEarlierPreferences_KeepsThemWhenNothingChanged() =>
        Gen.Select(AnyValues, AnyValues).Sample(
            static (first, second) =>
            {
                var earlier = Win32Preferences.From(first);
                var next = Win32Preferences.From(second, earlier);
                return ReferenceEquals(Win32Preferences.From(first, earlier), earlier)
                    && next == Win32Preferences.From(second)
                    && ReferenceEquals(next, earlier) == (Win32Preferences.From(second) == earlier);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies reading the system again gives the preferences already read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_AgainWithNoChange_GivesTheSameInstance()
    {
        var first = Win32Preferences.Read(SystemPreferences.Unknown);

        await Assert.That(Win32Preferences.Read(first)).IsSameReferenceAs(first);
    }

    /// <summary>Verifies the system's own preferences are read, with a language and a usable text size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_TheSystem_GivesALocaleAndATextScale()
    {
        var read = Win32Preferences.Read();

        await Assert.That(read.Locale).IsNotEmpty();
        await Assert.That(read.TextScale).IsGreaterThan(0);
    }

    /// <summary>Verifies a window passes sleep, waking, new displays and the end of the session on, and answers that it may end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_PassesTheSystemsNewsOn()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var kinds = new List<SystemNoticeKind>();
        var events = new List<WindowEventKind>();
        var refuse = false;
        using var notices = window.SystemMonitor!.Notices.Subscribe(notice =>
        {
            kinds.Add(notice.Kind);
            notice.Cancel = refuse;
        });
        using var subscription = window.Events.Subscribe(value => events.Add(value.Kind));
        var handle = (nint)window.NativeHandle;

        _ = Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Suspend, 0);
        _ = Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Resume, 0);
        _ = Win32WindowClass.WindowProcedure(handle, DisplayChange, 0, 0);
        var may = Win32WindowClass.WindowProcedure(handle, QueryEndSession, 0, 0);
        refuse = true;
        var mayNot = Win32WindowClass.WindowProcedure(handle, QueryEndSession, 0, 0);

        await Assert.That(may).IsEqualTo(1);
        await Assert.That(mayNot).IsEqualTo(0);
        await Assert.That(events).Contains(WindowEventKind.DisplaysChanged);
        await Assert.That(kinds).Contains(SystemNoticeKind.Suspending);
        await Assert.That(kinds).Contains(SystemNoticeKind.Resumed);
        await Assert.That(kinds).Contains(SystemNoticeKind.SessionEnding);

        _ = Win32WindowClass.WindowProcedure(handle, SettingChange, 0, 0);
        await Assert.That(window.SystemMonitor!.Preferences.Locale).IsNotEmpty();
    }

    /// <summary>Verifies a window nothing listens to answers the system's messages, and lets the session end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_NotAskedForItsMonitor_StillAnswers()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.NativeHandle;

        _ = Win32WindowClass.WindowProcedure(handle, SettingChange, 0, 0);
        var suspend = Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Suspend, 0);
        var resume = Win32WindowClass.WindowProcedure(handle, PowerBroadcast, Resume, 0);
        var may = Win32WindowClass.WindowProcedure(handle, QueryEndSession, 0, 0);

        await Assert.That(suspend).IsEqualTo(1);
        await Assert.That(resume).IsEqualTo(1);
        await Assert.That(may).IsEqualTo(1);
    }
}
