// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Tests.Accessibility;
using HyperPresentation.Windowing.Tests.DBus;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Runs the Linux services against generated bus addresses, file lists, chooser requests and answers, accessibility settings and
/// display sessions. Each may answer or report that it cannot, and nothing else may throw.
/// </summary>
/// <param name="fixture">The private bus shared by the tests of this class.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
public sealed class LinuxServicesFuzzTests(AccessibilityBusFixture fixture)
{
    /// <summary>The longest text generated.</summary>
    private const int MostText = 24;

    /// <summary>The ways there are to open a window.</summary>
    private const int OpenOverloads = 4;

    /// <summary>The longest a chooser or a check may take, in seconds.</summary>
    private const double WaitSeconds = 30;

    /// <summary>Gets text made of the characters addresses, paths and names are written with.</summary>
    private static Gen<string> Text { get; } = Gen.String[Gen.Char["ab/%:,;= .#?é\r\n\t03"], 0, MostText];

    /// <summary>Gets a bus address entry: a transport, keys and values in any order.</summary>
    private static Gen<string> Entry { get; } = Gen.Select(
        Gen.OneOf(Gen.Const("unix:"), Gen.Const("tcp:"), Text),
        Gen.Select(Gen.OneOf(Gen.Const("path="), Gen.Const("abstract="), Gen.Const("guid="), Gen.Const("path"), Text), Text).Array[0, 1 + 1 + 1],
        static (transport, pairs) => transport + string.Join(',', pairs.Select(static pair => pair.Item1 + pair.Item2)));

    /// <summary>Gets a line of a file list.</summary>
    private static Gen<string> Line { get; } = Gen.Select(
        Gen.OneOf(Gen.Const("file://"), Gen.Const("FILE://"), Gen.Const("file:///tmp/"), Gen.Const("file://["), Gen.Const("http://"), Gen.Const("# "), Gen.Const(string.Empty)),
        Text,
        static (start, rest) => start + rest);

    /// <summary>Gets a kind of file the chooser offers.</summary>
    private static Gen<FileFilter> Filter { get; } = Gen.Select(Text, Text.Array[0, 1 + 1], static (name, patterns) => new FileFilter(name, patterns));

    /// <summary>Verifies any address, file list and resource is read without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsReadAsAnAddressOrAFileList()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Gen.Const((string?)null), Entry.Array[0, 1 + 1].Select(static entries => (string?)string.Join(';', entries))), Line.Array[0, 1 + 1 + 1], Gen.Bool, Gen.Bool)
            .Sample(
                (address, lines, present, keep) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var scope = new EnvironmentVariableScope(DBusAddress.SessionVariable, address);
                    var session = DBusAddress.Session();
                    var endPoints = DBusAddress.EndPoints(address ?? string.Empty);
                    var paths = FileUris.PathsOf(string.Join("\r\n", lines));
                    using var resource = present ? new MemoryStream() : null;
                    var kept = Platform.Linux.Disposal.KeepIf(resource, _ => keep);
                    return session == (string.IsNullOrEmpty(address) ? null : address)
                        && endPoints.Count <= (address ?? string.Empty).Split(';').Length
                        && paths.Length <= lines.Sum(static line => line.Split(['\r', '\n']).Length)
                        && ReferenceEquals(kept, keep ? resource : null);
                },
                iter: FuzzCounts.Iterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any request to the chooser ends with the paths chosen, or with a report that it is unavailable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoice_EndsWithPathsOrAReport()
    {
        RequireBus();
        var request = Gen.Select(
            Text,
            Gen.OneOf(Gen.Const((string?)null), Text.Select(static text => (string?)text)),
            Gen.Bool,
            Gen.Bool,
            Text,
            Filter.Array[0, 1 + 1],
            static (folder, save, multiple, directories, title, filters) => new FilePickerRequest(folder, save, multiple, directories, title) { Filters = filters });
        var answer = Gen.Select(
            Gen.Enum<PortalAnswerKind>(),
            Line.Array[0, 1 + 1 + 1],
            Gen.OneOf("choices", "uris", "writable").Array[0, 1 + 1],
            static (kind, uris, others) => new PortalAnswer(kind, uris) { OtherKeys = others });
        var checkedCases = 0;
        await Gen.Select(request, answer, Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))), Text)
            .SampleAsync(
                async (request, answer, listening, parent) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var connection = await fixture.Bus!.ConnectAsync();
                    var portal = listening ? await FakePortal.StartAsync(connection, answer) : null;
                    if (!listening)
                    {
                        await AccessibilityBusFixture.WaitUntilFreeAsync(connection, FakePortal.PortalName);
                    }

                    return await Choose(request, parent, answer.Kind, portal);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a chooser response gives the paths of its local files when it succeeded, and nothing when it did not.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyResponse_GivesTheLocalPathsOfASuccess() =>
        Gen.Select(Gen.UInt[0, 1 + 1], Gen.String[Gen.Char["ab %#?é03"], 0, 1 + 1 + 1].Array[0, 1 + 1]).Sample(
            static (code, names) =>
            {
                var builder = new WireBuilder(false);
                builder.Header(DBusMessageType.Signal, DBusProtocol.NoReplyExpected, 1);
                builder.EndHeader();
                builder.UInt32(code);
                var results = builder.ArrayStart(DBusProtocol.StructAlignment);
                builder.Pad(DBusProtocol.StructAlignment);
                builder.String("uris");
                builder.Signature("as");
                var uris = builder.ArrayStart(DBusProtocol.IntAlignment);
                foreach (var name in names)
                {
                    builder.String($"file:///{Uri.EscapeDataString($"x{name}z")}");
                }

                builder.ArrayEnd(uris);
                builder.ArrayEnd(results);
                using var response = WireMessages.Read(builder.ToMessage());
                var paths = PortalFileChooser.ReadPaths(response);
                return paths.SequenceEqual(code == 0 ? names.Select(static name => $"/x{name}z") : []);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies the accessibility checks answer whatever the session bus holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySessionBus_AnswersWhetherAssistiveTechnologyIsOn()
    {
        RequireBus();
        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, 1 + 1], Gen.Bool, Text).SampleAsync(
            async (kind, enabled, name) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var service = kind == 0 ? await fixture.StartBusServiceAsync(enabled) : null;
                using var scope = new EnvironmentVariableScope(DBusAddress.SessionVariable, kind == 1 + 1 ? null : fixture.Bus!.Address);
                var on = await LinuxAccessibility.IsAssistiveTechnologyEnabled().ToTask();
                using var server = await LinuxAccessibility.Start(new ScriptedAccessibleTree()).ToTask();
                server?.Dispose();
                var logger = new RecordingLogger();
                var heard = await LinuxAccessibility.IsAssistiveTechnologyEnabled(logger).ToTask();
                using var logged = await LinuxAccessibility.Start(new ScriptedAccessibleTree(), logger).ToTask();
                using var direct = await AtSpiServer.TryStart(new ScriptedAccessibleTree(), logger).ToTask();
                direct?.Dispose();
                var picking = PortalFileChooser.Pick(new(name, null, false, false, name), name);
                using var session = await SessionBus.TryConnect().ToTask();
                using var missing = await SessionBus.TryConnect($"unix:path=/nonexistent/{Uri.EscapeDataString(name)}").ToTask();
                return heard == on && (picking is null) == (kind == 1 + 1) && on == (kind == 0 && enabled) && (session is null) == (kind == 1 + 1) && missing is null;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a bridge attached any number of times starts when assistive technology is on, and stops whenever it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBridge_StartsAndStops()
    {
        RequireBus();
        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Int[1, 1 + 1], Gen.Bool, Text).SampleAsync(
            async (kind, attaches, wait, name) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var address = kind == 1 ? $"unix:path=/nonexistent/{Uri.EscapeDataString(name)}" : fixture.Bus!.Address;
                using var service = kind == 0 ? null : await fixture.StartBusServiceAsync(kind != 1 + 1, address);
                using var registry = kind == 0 ? null : await fixture.StartRegistryAsync();
                var bridge = kind == 1 + 1 + 1 && wait ? new AtSpiAccessibilityBridge() : new AtSpiAccessibilityBridge(new RecordingLogger());
                for (var i = 0; i < attaches; i++)
                {
                    bridge.Attach(new ScriptedAccessibleTree());
                }

                var active = kind == 1 + 1 + 1 && wait;
                if (active)
                {
                    await BecomesActive(bridge);
                    await bridge.Settled;
                }

                var was = bridge.IsAssistiveTechnologyActive;
                bridge.Dispose();
                bridge.Dispose();
                return (!active || was) && !bridge.IsAssistiveTechnologyActive;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a server that starts is kept only by a bridge not yet disposed, and one that does not start is passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyServerStartedAroundDisposal_IsStoppedWithTheBridge()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (disposedFirst, started) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bridge = new AtSpiAccessibilityBridge();
                if (disposedFirst)
                {
                    bridge.Dispose();
                }

                using var server = new StartedServer();
                bridge.Started(started ? server : null);
                var running = bridge.IsAssistiveTechnologyActive;
                var stoppedAtOnce = server.IsDisposed;
                bridge.Dispose();
                return running == (started && !disposedFirst) && stoppedAtOnce == (started && disposedFirst) && server.IsDisposed == started;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any mix of compositor, X server and preference opens a window or says there is no display.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_OpensAWindowOrSaysThereIsNoDisplay()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(WaitSeconds));
        var display = await XServerHost.GetDisplayAsync(limit.Token);
        var checkedCases = 0;
        Gen.Select(
            Gen.Int[0, 1 + 1],
            Gen.Select(Gen.Bool, Gen.Bool),
            Gen.OneOf(Gen.Const((string?)null), Gen.Const((string?)":987"), Gen.Const(display)),
            Gen.Enum<RenderBackendPreference>(),
            Gen.OneOf("app", "hyperpresentation-tests", " ", string.Empty))
            .Sample(
                (compositorKind, offers, x11, preference, id) =>
                {
                    var overload = Interlocked.Increment(ref checkedCases) % OpenOverloads;
                    using var compositor = compositorKind == 0 ? new FakeWaylandCompositor(new() { HasShell = offers.Item1, HasDmabuf = offers.Item2 }) : null;
                    var socket = compositorKind == 1 ? "/nonexistent/wayland-0" : compositor?.SocketPath;
                    using var wayland = new EnvironmentVariableScope("WAYLAND_DISPLAY", socket);
                    using var server = new EnvironmentVariableScope("DISPLAY", x11);
                    try
                    {
                        return Opens(overload, preference, id);
                    }
                    catch (ArgumentException)
                    {
                        return string.IsNullOrWhiteSpace(id);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        // A Wayland session fails on its own; only a session without one turns to X11.
                        return socket is null ? x11 != display || display is null : compositor is null || !offers.Item1;
                    }
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Opens one window through one of the overloads, and closes it. The compositor serves one connection, so only one is opened.</summary>
    /// <param name="overload">Which overload.</param>
    /// <param name="preference">The render preference.</param>
    /// <param name="id">The application id.</param>
    /// <returns><see langword="true"/> when a window came of it.</returns>
    private static bool Opens(int overload, RenderBackendPreference preference, string id)
    {
        switch (overload)
        {
            case 0:
            {
                using var window = LinuxPlatform.Open(id, preference);
                return window.Window is not null;
            }

            case 1:
            {
                using var window = LinuxPlatform.Open(id, preference, NullLogger.Instance);
                return window.Window is not null;
            }

            case 1 + 1:
            {
                using var window = LinuxWindows.Open(preference, new RecordingAccessibilityBridge(), id, out var system);
                return window is not null && Enum.IsDefined(system);
            }

            default:
            {
                using var window = LinuxWindows.Open(preference, new RecordingAccessibilityBridge(), id, NullLogger.Instance, out var system);
                return window is not null && Enum.IsDefined(system);
            }
        }
    }

    /// <summary>Waits until a bridge reports that it serves assistive technology.</summary>
    /// <param name="bridge">The bridge.</param>
    /// <returns>A task representing the wait.</returns>
    private static async Task BecomesActive(AtSpiAccessibilityBridge bridge)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(WaitSeconds));
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
        while (!bridge.IsAssistiveTechnologyActive)
        {
            _ = await timer.WaitForNextTickAsync(limit.Token).ConfigureAwait(false);
        }
    }

    /// <summary>Asks the chooser and checks how it ends.</summary>
    /// <param name="request">What is asked for.</param>
    /// <param name="parent">The parent window's identifier.</param>
    /// <param name="kind">What the portal does.</param>
    /// <param name="portal">The portal, or <see langword="null"/> when the bus has none.</param>
    /// <returns><see langword="true"/> when it ends as it should.</returns>
    private async Task<bool> Choose(FilePickerRequest request, string parent, PortalAnswerKind kind, FakePortal? portal)
    {
        var picked = PortalFileChooser.Pick(request, parent, fixture.Bus!.Address);
        if (picked is null)
        {
            return false;
        }

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(WaitSeconds));
        if (portal is not null && kind == PortalAnswerKind.Silent)
        {
            // The user never answers, so the app stops waiting once the portal has the request.
            using var waiting = picked.Subscribe(static _ => { });
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
            while (portal.Calls.Count == 0)
            {
                _ = await timer.WaitForNextTickAsync(limit.Token).ConfigureAwait(false);
            }

            return true;
        }

        try
        {
            var paths = await picked.ToTask(limit.Token).ConfigureAwait(false);
            return kind == PortalAnswerKind.Chosen || paths.Length == 0;
        }
        catch (IOException)
        {
            return portal is null;
        }
    }

    /// <summary>Skips a test where no private bus can run.</summary>
    private void RequireBus()
    {
        if (fixture.Bus is null)
        {
            Skip.Test("No dbus-daemon is installed.");
        }
    }

    /// <summary>A server that says whether it has been stopped.</summary>
    private sealed class StartedServer : IDisposable
    {
        /// <summary>Gets a value indicating whether the server was stopped.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => IsDisposed = true;
    }
}
