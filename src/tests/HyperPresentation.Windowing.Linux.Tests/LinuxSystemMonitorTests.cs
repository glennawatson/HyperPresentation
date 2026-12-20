// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests.DBus;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what the Linux monitor hears from scripted session and system buses.</summary>
public sealed class LinuxSystemMonitorTests
{
    /// <summary>The desktop portal's object.</summary>
    private const string PortalPath = "/org/freedesktop/portal/desktop";

    /// <summary>The inhibit portal.</summary>
    private const string Inhibit = "org.freedesktop.portal.Inhibit";

    /// <summary>The settings portal.</summary>
    private const string Settings = "org.freedesktop.portal.Settings";

    /// <summary>The shared appearance namespace.</summary>
    private const string Appearance = "org.freedesktop.appearance";

    /// <summary>The signal of a changed setting.</summary>
    private const string SettingChanged = "SettingChanged";

    /// <summary>The key of the colour scheme.</summary>
    private const string ColorScheme = "color-scheme";

    /// <summary>Logind's object.</summary>
    private const string LoginPath = "/org/freedesktop/login1";

    /// <summary>Logind's interface.</summary>
    private const string LoginManager = "org.freedesktop.login1.Manager";

    /// <summary>The signal of sleep and waking.</summary>
    private const string Sleeping = "PrepareForSleep";

    /// <summary>The signal of the session's state.</summary>
    private const string StateChanged = "StateChanged";

    /// <summary>The key of the text size.</summary>
    private const string TextScale = "text-scaling-factor";

    /// <summary>A language and region.</summary>
    private const string Language = "en-AU";

    /// <summary>GNOME's interface namespace.</summary>
    private const string Gnome = "org.gnome.desktop.interface";

    /// <summary>The monitor session's path.</summary>
    private const string SessionPath = "/org/freedesktop/portal/desktop/session/s";

    /// <summary>The session state of a session asking whether it may end.</summary>
    private const uint QueryEnd = 2;

    /// <summary>The notices sent: preferences read, power saving read, theme changed, sleep, waking and the end of the session.</summary>
    private const int Told = 6;

    /// <summary>The text size the portal gives.</summary>
    private const double Scale = 1.5;

    /// <summary>The inhibit portal's call that starts watching the session.</summary>
    private const string CreateMonitor = "CreateMonitor";

    /// <summary>The most signals of one fuzzed run.</summary>
    private const int MostSignals = 24;

    /// <summary>How many pairs of buses the fuzzed signals are sent over.</summary>
    private const int FuzzedBuses = 20;

    /// <summary>The longest wait for a notice.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(10);

    /// <summary>Writes a signal's body.</summary>
    /// <param name="writer">The writer, at the start of the body.</param>
    private delegate void Body(ref DBusMessageWriter writer);

    /// <summary>Verifies the preferences are read, changes and sleep are heard, and an end of session is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScriptedBuses_AreHeard()
    {
        await using var session = FakeBus.Start();
        await using var system = FakeBus.Start();
        var monitor = new LinuxSystemMonitor(session.Address, system.Address);
        var kinds = new List<string>();
        var heard = new SemaphoreSlim(0);
        using var preferences = monitor.PreferencesChanged.Subscribe(_ => Hear(nameof(ISystemMonitor.PreferencesChanged), null, kinds, heard));
        using var suspending = monitor.Suspending.Subscribe(notice => Hear(nameof(ISystemMonitor.Suspending), notice, kinds, heard));
        using var resumed = monitor.Resumed.Subscribe(_ => Hear(nameof(ISystemMonitor.Resumed), null, kinds, heard));
        using var ending = monitor.SessionEnding.Subscribe(notice => Hear(nameof(ISystemMonitor.SessionEnding), notice, kinds, heard));

        await Task.WhenAll(session.GreetAsync(), system.GreetAsync());
        await Task.WhenAll(ServeAsync(session, CreateMonitor), ServeAsync(system, "AddMatch"));
        await monitor.Started.WaitAsync(session.Token);
        var read = monitor.Preferences;

        await ChangeAsync(session, system);
        using var inhibit = await session.ReceiveAsync();
        using var response = await session.ReceiveAsync();
        for (var i = 0; i < Told; i++)
        {
            _ = await heard.WaitAsync(Longest, session.Token);
        }

        using (Assert.Multiple())
        {
            await Assert.That(read.Theme).IsEqualTo(SystemTheme.Dark);
            await Assert.That(read.HighContrast).IsTrue();
            await Assert.That(read.ReducedMotion).IsTrue();
            await Assert.That(read.TextScale).IsEqualTo(Scale);
            await Assert.That(read.PowerSaving).IsTrue();
            await Assert.That(monitor.Preferences.Theme).IsEqualTo(SystemTheme.Light);
            await Assert.That(inhibit.Member).IsEqualTo("Inhibit");
            await Assert.That(response.Member).IsEqualTo("QueryEndResponse");
            await Assert.That(kinds).Contains(nameof(ISystemMonitor.Suspending));
            await Assert.That(kinds).Contains(nameof(ISystemMonitor.Resumed));
            await Assert.That(kinds).Contains(nameof(ISystemMonitor.SessionEnding));
            await Assert.That(kinds).Contains(nameof(ISystemMonitor.PreferencesChanged));
        }

        // The refusal is lifted once the session says it is running again, which also shows the signals before it were read.
        await ChangeMoreAsync(session, system);
        using var close = await session.ReceiveAsync();

        using (Assert.Multiple())
        {
            await Assert.That(close.Member).IsEqualTo("Close");
            await Assert.That(monitor.Preferences.PowerSaving).IsFalse();
            await Assert.That(monitor.Preferences.TextScale).IsEqualTo(Scale + 1);
            await Assert.That(monitor.Preferences.Theme).IsEqualTo(SystemTheme.Unknown);
        }

        // A session end the app lets pass is only answered, with no inhibit.
        await SendStateAsync(session, QueryEnd);
        using var allowed = await session.ReceiveAsync();
        await Assert.That(allowed.Member).IsEqualTo("QueryEndResponse");

        monitor.Dispose();
        monitor.Dispose();
    }

    /// <summary>Verifies a monitor closed while it connects leaves its buses and ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedWhileConnecting_Ends()
    {
        await using var session = FakeBus.Start();
        var monitor = new LinuxSystemMonitor(session.Address, null);

        await session.AcceptAsync();
        monitor.Dispose();
        await monitor.Started.WaitAsync(session.Token);

        await Assert.That(monitor.Preferences.Theme).IsEqualTo(SystemTheme.Unknown);
    }

    /// <summary>Verifies a bus that leaves while the monitor is still asking it leaves the preferences unknown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BusLeavingDuringAQuestion_LeavesThePreferencesUnknown()
    {
        var session = FakeBus.Start();
        using var monitor = new LinuxSystemMonitor(session.Address, null);
        var token = session.Token;
        await session.GreetAsync();
        using (await session.ReceiveAsync())
        {
            await session.DisposeAsync();
        }

        await monitor.Started.WaitAsync(token);

        await Assert.That(monitor.Preferences.Theme).IsEqualTo(SystemTheme.Unknown);
    }

    /// <summary>Verifies either source of less movement asks for reduced motion.</summary>
    /// <param name="asked">Whether the appearance settings ask for it.</param>
    /// <param name="animationsOff">Whether GNOME's animations are off.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task ReducedMotion_ComesFromEitherSource([Matrix(false, true)] bool asked, [Matrix(false, true)] bool animationsOff)
    {
        var settings = LinuxSettings.Unknown with { ReducedMotion = asked, AnimationsOff = animationsOff };

        await Assert.That(settings.ToPreferences(Language).ReducedMotion).IsEqualTo(asked || animationsOff);
    }

    /// <summary>Verifies a system with no buses, or buses that are not there, leaves every preference unknown.</summary>
    /// <param name="address">The bus address.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("unix:path=/nonexistent/bus")]
    public async Task NoBus_KnowsNothing(string? address)
    {
        using var monitor = new LinuxSystemMonitor(address, address);

        await monitor.Started;

        await Assert.That(monitor.Preferences.Theme).IsEqualTo(SystemTheme.Unknown);
        await Assert.That(monitor.Preferences.TextScale).IsEqualTo(1);
    }

    /// <summary>Fuzzes the appearance settings: any values read as preferences that hold them.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyAppearance_ReadsAsPreferences() =>
        Gen.Select(Gen.UInt[0, QueryEnd + 1], Gen.Bool, Gen.Bool, Gen.Double[Scale, Scale + 1]).Sample(
            static (scheme, contrast, animations, scale) =>
            {
                var settings = LinuxSettings.Unknown with
                {
                    Theme = scheme == 1 ? SystemTheme.Dark : SystemTheme.Unknown,
                    HighContrast = contrast,
                    AnimationsOff = !animations,
                    TextScale = scale,
                };
                var read = settings.ToPreferences(Language);
                return read.Theme == settings.Theme && read.HighContrast == contrast && read.ReducedMotion != animations
                    && Math.Abs(read.TextScale - scale) < double.Epsilon && read.Locale == Language;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes signals in any order, unreadable ones among them: the preferences end as the last readable one says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public Task AnySignals_EndAsTheLastReadableOneSays() =>
        Gen.Select(Gen.UInt[0, QueryEnd], Gen.Bool).Array[0, MostSignals]
            .SampleAsync(HearsAsync, iter: FuzzedBuses, threads: 1);

    /// <summary>Sends theme changes to a monitor and checks where it ends.</summary>
    /// <param name="signals">Each colour scheme, and whether an unreadable signal follows it.</param>
    /// <returns><see langword="true"/> when the monitor ends as the last change says, having heard one sleep.</returns>
    private static async Task<bool> HearsAsync((uint Scheme, bool Damaged)[] signals)
    {
        await using var session = FakeBus.Start();
        await using var system = FakeBus.Start();
        using var monitor = new LinuxSystemMonitor(session.Address, system.Address);
        var slept = new SemaphoreSlim(0);
        var sleeps = 0;
        using var subscription = monitor.Suspending.Subscribe(notice =>
        {
            sleeps += notice is null ? 0 : 1;
            _ = slept.Release();
        });
        await Task.WhenAll(session.GreetAsync(), system.GreetAsync());
        await Task.WhenAll(ServeAsync(session, CreateMonitor), ServeAsync(system, "AddMatch"));
        await monitor.Started.WaitAsync(session.Token);
        var theme = monitor.Preferences.Theme;
        foreach (var (scheme, damaged) in signals)
        {
            theme = scheme switch { 1 => SystemTheme.Dark, 0 => SystemTheme.Unknown, _ => SystemTheme.Light };
            await SendSettingAsync(session, Appearance, ColorScheme, "u", (ref DBusMessageWriter writer) => writer.WriteUInt32(scheme));
            if (damaged)
            {
                await SendAsync(session, PortalPath, Settings, SettingChanged, "u", Unreadable);
            }
        }

        // A last change on the same bus, then a sleep on the other: once both are heard, all before them were.
        var last = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scaled = monitor.PreferencesChanged.Subscribe(preferences =>
        {
            if (Math.Abs(preferences.TextScale - (Scale + 1)) < double.Epsilon)
            {
                _ = last.TrySetResult();
            }
        });
        await SendSettingAsync(session, Gnome, TextScale, "d", static (ref DBusMessageWriter writer) => writer.WriteDouble(Scale + 1));
        await SendAsync(system, LoginPath, LoginManager, Sleeping, "b", static (ref DBusMessageWriter writer) => writer.WriteBool(true));
        await last.Task.WaitAsync(Longest, session.Token);
        _ = await slept.WaitAsync(Longest, session.Token);

        return monitor.Preferences.Theme == theme && sleeps == 1;
    }

    /// <summary>Keeps what was heard, and refuses and answers a notice that asks.</summary>
    /// <param name="name">The observable that spoke.</param>
    /// <param name="notice">The notice, or <see langword="null"/> for news that asks nothing.</param>
    /// <param name="kinds">What was heard.</param>
    /// <param name="heard">Signals each notice.</param>
    private static void Hear(string name, SystemNotice? notice, List<string> kinds, SemaphoreSlim heard)
    {
        lock (kinds)
        {
            // The first end of the session is refused and any later one is let pass.
            notice?.Cancel = !kinds.Contains(nameof(ISystemMonitor.SessionEnding));
            kinds.Add(name);
        }

        notice?.Answer();
        _ = heard.Release();
    }

    /// <summary>Sends a changed theme, sleep, waking and the end of the session.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="system">The system bus.</param>
    /// <returns>A task that ends once they are sent.</returns>
    private static async Task ChangeAsync(FakeBus session, FakeBus system)
    {
        await SendAsync(session, PortalPath, Settings, SettingChanged, "ssv", static (ref DBusMessageWriter writer) =>
        {
            writer.WriteString(Appearance);
            writer.WriteString(ColorScheme);
            writer.WriteSignature("u");
            writer.WriteUInt32(QueryEnd);
        });
        await SendAsync(system, LoginPath, LoginManager, Sleeping, "b", static (ref DBusMessageWriter writer) => writer.WriteBool(true));
        await SendAsync(system, LoginPath, LoginManager, Sleeping, "b", static (ref DBusMessageWriter writer) => writer.WriteBool(false));
        await SendAsync(session, PortalPath, Inhibit, StateChanged, "oa{sv}", static (ref DBusMessageWriter writer) =>
        {
            writer.WriteObjectPath(SessionPath);
            var state = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString("session-state");
            writer.WriteSignature("u");
            writer.WriteUInt32(QueryEnd);
            writer.WriteDictionaryEnd(state);
        });
    }

    /// <summary>Sends settings and properties the monitor passes over or cannot read, more changes, and then that the session runs.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="system">The system bus.</param>
    /// <returns>A task that ends once they are sent.</returns>
    private static async Task ChangeMoreAsync(FakeBus session, FakeBus system)
    {
        await ChangeSettingsAsync(session);
        await ChangePowerAsync(session, "org.example.Other");
        await ChangePowerAsync(session, "org.freedesktop.portal.PowerProfileMonitor");
        await SendAsync(session, PortalPath, Settings, SettingChanged, "u", Unreadable);
        await SendAsync(session, PortalPath, "org.freedesktop.DBus.Properties", "PropertiesChanged", "u", Unreadable);
        await SendAsync(session, PortalPath, Inhibit, StateChanged, "u", Unreadable);
        await SendAsync(system, LoginPath, LoginManager, Sleeping, "u", Unreadable);
        await SendStateAsync(session, 1);
    }

    /// <summary>Writes a length no message holds.</summary>
    /// <param name="writer">The writer.</param>
    private static void Unreadable(ref DBusMessageWriter writer) => writer.WriteUInt32(uint.MaxValue);

    /// <summary>Sends settings of GNOME, of the shared appearance and of a namespace nothing reads.</summary>
    /// <param name="session">The session bus.</param>
    /// <returns>A task that ends once they are sent.</returns>
    private static async Task ChangeSettingsAsync(FakeBus session)
    {
        await SendSettingAsync(session, Gnome, TextScale, "d", static (ref DBusMessageWriter writer) => writer.WriteDouble(Scale + 1));
        await SendSettingAsync(session, Gnome, TextScale, "d", static (ref DBusMessageWriter writer) => writer.WriteDouble(0));
        await SendSettingAsync(session, Gnome, "enable-animations", "b", static (ref DBusMessageWriter writer) => writer.WriteBool(true));
        await SendSettingAsync(session, Gnome, "font-name", "s", static (ref DBusMessageWriter writer) => writer.WriteString("Sans"));
        await SendSettingAsync(session, Appearance, "reduced-motion", "u", static (ref DBusMessageWriter writer) => writer.WriteUInt32(0));
        await SendSettingAsync(session, Appearance, "accent-color", "u", static (ref DBusMessageWriter writer) => writer.WriteUInt32(1));
        await SendSettingAsync(session, Appearance, ColorScheme, "u", static (ref DBusMessageWriter writer) => writer.WriteUInt32(0));
        await SendSettingAsync(session, "org.example", "unrelated-setting", "u", static (ref DBusMessageWriter writer) => writer.WriteUInt32(1));
    }

    /// <summary>Sends one changed setting.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="space">The namespace.</param>
    /// <param name="setting">The setting's name.</param>
    /// <param name="signature">The value's type.</param>
    /// <param name="value">Writes the value.</param>
    /// <returns>A task that ends once it is sent.</returns>
    private static Task SendSettingAsync(FakeBus session, string space, string setting, string signature, Body value) =>
        SendAsync(session, PortalPath, Settings, SettingChanged, "ssv", (ref DBusMessageWriter writer) =>
        {
            writer.WriteString(space);
            writer.WriteString(setting);
            writer.WriteSignature(signature);
            value(ref writer);
        });

    /// <summary>Sends that the power saver went off, with a property nothing reads.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="owner">The interface whose properties changed.</param>
    /// <returns>A task that ends once it is sent.</returns>
    private static Task ChangePowerAsync(FakeBus session, string owner) =>
        SendAsync(session, PortalPath, "org.freedesktop.DBus.Properties", "PropertiesChanged", "sa{sv}as", (ref DBusMessageWriter writer) =>
        {
            writer.WriteString(owner);
            var changed = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString("version");
            writer.WriteSignature("u");
            writer.WriteUInt32(1);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("power-saver-enabled");
            writer.WriteVariantBool(false);
            writer.WriteDictionaryEnd(changed);
            writer.WriteStringArray([]);
        });

    /// <summary>Sends the session's state, with an entry nothing reads.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="value">The state.</param>
    /// <returns>A task that ends once it is sent.</returns>
    private static Task SendStateAsync(FakeBus session, uint value) =>
        SendAsync(session, PortalPath, Inhibit, StateChanged, "oa{sv}", (ref DBusMessageWriter writer) =>
        {
            writer.WriteObjectPath(SessionPath);
            var state = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString("screensaver-active");
            writer.WriteVariantBool(false);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("session-state");
            writer.WriteSignature("u");
            writer.WriteUInt32(value);
            writer.WriteDictionaryEnd(state);
        });

    /// <summary>Answers the monitor's calls until it has made a call of one name.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="last">The member of the last call to answer.</param>
    /// <returns>A task that ends once it is answered.</returns>
    private static async Task ServeAsync(FakeBus bus, string last)
    {
        while (true)
        {
            using var call = await bus.ReceiveAsync();
            await bus.SendAsync(WireMessages.Bytes(Answer(call), bus.NextSerial()));
            if (call.Member == last)
            {
                return;
            }
        }
    }

    /// <summary>Writes the reply to one of the monitor's calls.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The reply.</returns>
    private static DBusOutgoingMessage Answer(DBusMessage call)
    {
        var signature = call.Member switch
        {
            "ReadAll" => "a{sa{sv}}",
            "Get" => "v",
            CreateMonitor => "o",
            _ => null,
        };
        using var writer = DBusMessageWriter.Reply(call, signature);
        if (call.Member == "Get")
        {
            writer.WriteVariantBool(true);
        }
        else if (call.Member == CreateMonitor)
        {
            writer.WriteObjectPath(SessionPath);
        }
        else if (call.Member == "ReadAll")
        {
            var spaces = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString(Appearance);
            var appearance = writer.WriteDictionaryStart();
            foreach (var setting in (string[])[ColorScheme, "contrast"])
            {
                writer.WriteDictionaryEntryStart();
                writer.WriteString(setting);
                writer.WriteSignature("u");
                writer.WriteUInt32(1);
            }

            writer.WriteDictionaryEnd(appearance);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("org.gnome.desktop.interface");
            var interfaces = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString(TextScale);
            writer.WriteVariantDouble(Scale);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("enable-animations");
            writer.WriteVariantBool(false);
            writer.WriteDictionaryEnd(interfaces);
            writer.WriteDictionaryEnd(spaces);
        }

        return writer.CreateMessage();
    }

    /// <summary>Sends a signal to the monitor.</summary>
    /// <param name="bus">The bus.</param>
    /// <param name="path">The object.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The signal.</param>
    /// <param name="signature">The body's signature.</param>
    /// <param name="body">Writes the body.</param>
    /// <returns>A task that ends once it is sent.</returns>
    private static Task SendAsync(FakeBus bus, string path, string interfaceName, string member, string signature, Body body) =>
        bus.SendAsync(Signal(bus.NextSerial(), path, interfaceName, member, signature, body));

    /// <summary>Writes a signal's bytes.</summary>
    /// <param name="serial">The message's number.</param>
    /// <param name="path">The object.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The signal.</param>
    /// <param name="signature">The body's signature.</param>
    /// <param name="body">Writes the body.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Signal(uint serial, string path, string interfaceName, string member, string signature, Body body)
    {
        // The body writes through this same writer: a copy would leave two owners of one rented buffer.
        var writer = DBusMessageWriter.Signal(path, interfaceName, member, signature);
        try
        {
            body(ref writer);
            return WireMessages.Bytes(writer.CreateMessage(), serial);
        }
        finally
        {
            writer.Dispose();
        }
    }
}
