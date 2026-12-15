// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Manages a Wayland window, types on it with any keyboard state and hands it GPU frames, against a compositor in the test that
/// accepts, refuses or never answers them and may break the connection.
/// </summary>
[NotInParallel]
public sealed class WaylandWindowFuzzTests
{
    /// <summary>Why the tests are skipped elsewhere.</summary>
    private const string LinuxOnly = "Wayland is on Linux.";

    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 20;

    /// <summary>The number of different detail values.</summary>
    private const int Details = 120;

    /// <summary>The largest output scale.</summary>
    private const int MostScale = 3;

    /// <summary>Every seat capability: a pointer, a keyboard and touch.</summary>
    private const uint AllCapabilities = 7;

    /// <summary>The most frames handed to the window, one more than it takes.</summary>
    private const int MostFrames = 5;

    /// <summary>The side of a frame.</summary>
    private const int Side = 16;

    /// <summary>The bytes in one row of a frame.</summary>
    private const int Stride = Side * 4;

    /// <summary>The evdev code of the left button.</summary>
    private const int LeftButton = 0x110;

    /// <summary>The longest a test waits for a close request to be reported, in seconds.</summary>
    private const double CloseSeconds = 20;

    /// <summary>The names a session is told the compositor listens on, none of which it does.</summary>
    private static readonly string?[] Displays = [null, string.Empty, "no-such-compositor", "/no/such/compositor", "also-missing"];

    /// <summary>How a window is asked to close.</summary>
    private enum Closing
    {
        /// <summary>The compositor asks while the window is still opening.</summary>
        WhileOpening = 0,

        /// <summary>The compositor asks once the window is open.</summary>
        ByTheCompositor = 1,

        /// <summary>The app asks.</summary>
        ByTheApp = 2,

        /// <summary>The compositor goes away.</summary>
        BySessionEnd = 3,
    }

    /// <summary>What a step does.</summary>
    private enum Act
    {
        /// <summary>The app manages the window.</summary>
        Manage = 0,

        /// <summary>The user presses a button on the window.</summary>
        Press = 1,

        /// <summary>The user types.</summary>
        Type = 2,

        /// <summary>The app hands the window new frames.</summary>
        Frames = 3,

        /// <summary>The app shows a frame.</summary>
        Show = 4,

        /// <summary>The compositor releases a buffer, or names one the window never made.</summary>
        Release = 5,

        /// <summary>The shell sizes the window.</summary>
        Configure = 6,

        /// <summary>The app draws.</summary>
        Draw = 7,

        /// <summary>The connection breaks.</summary>
        Break = 8,
    }

    /// <summary>Gets how a session is set up.</summary>
    private static Gen<Setup> Setups { get; } = Gen.Select(
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool),
        Gen.Enum<FakeDmabufAnswer>(),
        Gen.Int[0, Details - 1],
        static (flags, answer, chance) => new Setup(
            new()
            {
                HasSeat = flags.Item1 || flags.Item2,
                HasDmabuf = flags.Item3,
                HasDecoration = flags.Item4,
                HasExporter = flags.Item2,
                DmabufAnswer = answer,
                DmabufLinear = flags.Item1,
                KeepBuffers = flags.Item2 && flags.Item3,
            },
            chance));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Act.Manage, Act.Press, Act.Type, Act.Frames, Act.Show)), (FuzzCounts.Rare, Gen.Enum<Act>())),
        Gen.Int[0, Details - 1],
        Gen.Int[0, Details - 1],
        static (act, way, detail) => new Step(act, way, detail));

    /// <summary>Verifies any use of the window against any compositor fails only with the compositor's own error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUse_OfTheWindow_IsAnswered()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.Select(Setups, Steps.Array[1, MostSteps]).Sample(
            (setup, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(setup, steps);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that however a compositor answers for GPU buffers, a window draws before and after the session is lost.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAnswerForGpuBuffers_ThenALostSession_StillDraws()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        var preference = Gen.OneOf(RenderBackendPreference.Cpu, RenderBackendPreference.Vulkan);
        Gen.Select(preference, Gen.Shuffle(Enum.GetValues<FakeDmabufAnswer>()), Gen.Bool, Steps).Sample(
            (backend, answers, linear, step) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // Every answer is given in each case, in a generated order, so that none is left to chance.
                foreach (var answer in answers)
                {
                    if (!DrawAroundALostSession(new() { HasDmabuf = true, DmabufAnswer = answer, DmabufLinear = linear }, backend, step))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>
    /// Verifies that any change of the output's scale is applied to the frames after it, that releases of buffers the window never
    /// made are passed over, and that the window can be woken at any time.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOutputScale_IsAppliedToTheNextFrames()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostScale].Array[1, MostScale], Gen.Int[0, Details - 1]).Sample(
            (scales, unknown) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = WaylandWindowHarness.Start(new());
                foreach (var scale in scales)
                {
                    harness.Compositor.SendOutputScale(scale);
                    harness.Compositor.SendTo(uint.MaxValue - (uint)unknown, 0);
                    harness.Window.Wake();
                    _ = harness.Flush();
                    using var pass = harness.Window.Backend.BeginFrame();
                    pass.Clear((uint)scale);
                }

                return harness.Flush();
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>
    /// Verifies that however and whenever a window is asked to close, and however often it is read before anything follows it, the
    /// request is reported exactly once.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCloseBeforeTheWindowIsFollowed_IsReportedOnce()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        var preference = Gen.OneOf(RenderBackendPreference.Cpu, RenderBackendPreference.Vulkan);
        Gen.Select(preference, Gen.Bool, Gen.Int[1, MostScale], Gen.Shuffle(Enum.GetValues<Closing>())).Sample(
            (backend, dmabuf, pumps, closings) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // Every way of closing is tried in each case, in a generated order, so that none is left to chance.
                return Array.TrueForAll(closings, closing => CountCloses(backend, dmabuf, closing, pumps) == 1);
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>
    /// Verifies that a window draws with a GPU context it is handed or destroys it, whether or not it was handed one and whatever
    /// its compositor does with GPU buffers.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGpuContext_IsUsedOrDestroyed()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Enum<FakeDmabufAnswer>()).Sample(
            (linear, answer) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var options = new FakeWaylandOptions { DmabufAnswer = answer, DmabufLinear = linear };
                return HandOver(options, false)
                    && HandOver(options, true)
                    && HandOver(options with { HasDmabuf = true }, false)
                    && HandOver(options with { HasDmabuf = true }, true);
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies the seat may offer, take away and offer again the pointer and keyboard in any order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySeatCapabilities_AreTakenOnce()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.UInt[0, AllCapabilities].Array[1, MostScale].Sample(
            offered =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = WaylandWindowHarness.Start(new() { HasSeat = true });
                uint[] sent = [.. offered, AllCapabilities, 0, AllCapabilities];
                foreach (var capabilities in sent)
                {
                    harness.Compositor.SendCapabilities(capabilities);
                    _ = harness.Flush();
                }

                return harness.Flush();
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies a display name with no compositor behind it is reported as such.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMissingDisplay_IsRefused()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Displays), Gen.Bool, Gen.Int[0, Details - 1]).Sample(
            (display, hasRuntime, suffix) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var name = display is { Length: > 0 } ? $"{display}-{suffix}" : display;
                using var runtime = new EnvironmentVariableScope("XDG_RUNTIME_DIR", hasRuntime ? Path.GetTempPath() : null);
                using var scope = new EnvironmentVariableScope("WAYLAND_DISPLAY", name);
                return !WaylandWindow.IsAvailable() && !Opens();
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a compositor that offers too little, or hangs up, is reported while the window opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUnusableCompositor_IsReported()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Int[1, Details], Gen.Int[1, Details]).Sample(
            (hangsUp, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !Starts(new() { Width = width, Height = height, HangsUp = hangsUp, HasShell = hangsUp });
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tries to open a window against a compositor.</summary>
    /// <param name="options">The compositor.</param>
    /// <returns><see langword="true"/> when one opened.</returns>
    private static bool Starts(FakeWaylandOptions options)
    {
        try
        {
            using var harness = WaylandWindowHarness.Start(options);
            return true;
        }
        catch (Exception error) when (error is PlatformNotSupportedException or IOException or SocketException)
        {
            return false;
        }
    }

    /// <summary>Tries to open a window.</summary>
    /// <returns><see langword="true"/> when one opened.</returns>
    private static bool Opens()
    {
        try
        {
            using var window = new WaylandWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), "fuzz");
            return true;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Runs one session.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when nothing failed unexpectedly.</returns>
    private static bool Run(Setup setup, Step[] steps)
    {
        using var ownFrame = new EnvironmentVariableScope("HYPERPRESENTATION_OWN_WINDOW_FRAME", setup.Chance % (1 + 1 + 1 + 1) == 0 ? "1" : null);
        var preference = setup.Chance % MostSteps == 0 ? RenderBackendPreference.Vulkan : RenderBackendPreference.Cpu;
        using var harness = WaylandWindowHarness.Start(setup.Options, preference);
        if (setup.Chance % (1 + 1) == 0 && harness.Compositor.IdOf("wl_keyboard") != 0)
        {
            harness.Compositor.SendKeymap(WaylandSampleKeymap.Text);
        }

        var broken = false;
        foreach (var step in steps)
        {
            if (broken && IsFromCompositor(step.Act))
            {
                continue;
            }

            try
            {
                Take(harness, step);
                harness.Window.PumpEvents(0);
                broken |= step.Act == Act.Break;
                _ = broken || harness.Flush();
            }
            catch (Exception error) when (EndsTheSession(error, broken || step.Act == Act.Break))
            {
                // The compositor reported an error or went away, which ends the session.
                return true;
            }
        }

        return true;
    }

    /// <summary>Asks a new window to close, reads it while nothing follows it, then follows it and counts the close requests.</summary>
    /// <param name="preference">The backend asked for.</param>
    /// <param name="dmabuf">Whether the compositor takes GPU buffers.</param>
    /// <param name="closing">How the window is asked to close.</param>
    /// <param name="pumps">How often it is read before anything follows it.</param>
    /// <returns>The close requests reported.</returns>
    private static int CountCloses(RenderBackendPreference preference, bool dmabuf, Closing closing, int pumps)
    {
        using var compositor = new FakeWaylandCompositor(new() { ClosesWhileOpening = closing == Closing.WhileOpening, HasDmabuf = dmabuf });
        using var display = new EnvironmentVariableScope("WAYLAND_DISPLAY", compositor.SocketPath);
        using var window = new WaylandWindow(preference, new RecordingAccessibilityBridge(), "hyperpresentation-fuzz");
        Ask(compositor, window, closing);
        for (var i = 0; i < pumps; i++)
        {
            window.PumpEvents(0);
        }

        List<WindowEvent> events = [];
        using var following = window.Events.SubscribeSafe(events.Add, static error => throw new InvalidOperationException("A window signal failed.", error));
        var started = Stopwatch.GetTimestamp();
        while (events.TrueForAll(static found => found.Kind != WindowEventKind.CloseRequested) && Stopwatch.GetElapsedTime(started).TotalSeconds < CloseSeconds)
        {
            window.PumpEvents(1);
        }

        window.PumpEvents(0);
        window.PumpEvents(0);
        return events.Count(static found => found.Kind == WindowEventKind.CloseRequested);
    }

    /// <summary>Asks an open window to close. One asked while opening has already been.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="window">The window.</param>
    /// <param name="closing">How it is asked.</param>
    private static void Ask(FakeWaylandCompositor compositor, WaylandWindow window, Closing closing)
    {
        if (closing == Closing.ByTheCompositor)
        {
            compositor.SendClose();
        }
        else if (closing == Closing.ByTheApp)
        {
            window.AskToClose();
        }
        else if (closing == Closing.BySessionEnd)
        {
            compositor.Disconnect();
        }
    }

    /// <summary>Hands a window a GPU context, or none, and checks what becomes of it.</summary>
    /// <param name="options">The compositor.</param>
    /// <param name="hasContext">Whether the window is handed a context, on a machine with a GPU.</param>
    /// <returns><see langword="true"/> when a context not drawn with was destroyed, and one drawn with lasted as long as its backend.</returns>
    private static bool HandOver(FakeWaylandOptions options, bool hasContext)
    {
        using var harness = WaylandWindowHarness.Start(options);
        using var context = hasContext ? VulkanContext.TryCreate() : null;
        var backend = harness.Window.StartVulkan(context);
        var lasted = backend is null || (options.HasDmabuf && context?.IsDisposed == false);
        backend?.Dispose();
        return lasted && context?.IsDisposed != false;
    }

    /// <summary>Draws a frame, loses the session and draws again.</summary>
    /// <param name="options">The compositor.</param>
    /// <param name="preference">The backend asked for.</param>
    /// <param name="step">How the session is lost.</param>
    /// <returns><see langword="true"/> when nothing failed unexpectedly.</returns>
    private static bool DrawAroundALostSession(FakeWaylandOptions options, RenderBackendPreference preference, Step step)
    {
        using var harness = WaylandWindowHarness.Start(options, preference);
        Take(harness, step with { Act = Act.Draw });
        Break(harness.Compositor, step);
        Lose(harness);
        return Survives(harness, step);
    }

    /// <summary>Ends the session and reads until the window knows.</summary>
    /// <param name="harness">The window and its compositor.</param>
    private static void Lose(WaylandWindowHarness harness)
    {
        try
        {
            // Reading until the end of the stream is what tells the window the session is gone.
            harness.Compositor.Disconnect();
            harness.Window.PumpEvents(0);
            harness.Window.PumpEvents(0);
        }
        catch (Exception error) when (EndsTheSession(error, true))
        {
            // The compositor reported an error or went away.
        }
    }

    /// <summary>Hands over frames and draws once the session is gone.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The frames to hand over.</param>
    /// <returns><see langword="true"/> when nothing failed unexpectedly.</returns>
    private static bool Survives(WaylandWindowHarness harness, Step step)
    {
        try
        {
            Take(harness, step with { Act = Act.Frames });
            using var pass = harness.Window.Backend.BeginFrame();
            pass.Clear((uint)step.Way);
        }
        catch (Exception error) when (EndsTheSession(error, true))
        {
            // The lost session is found by the send.
        }

        return true;
    }

    /// <summary>Tells whether an error is the expected end of a session whose connection the compositor broke.</summary>
    /// <param name="error">The error.</param>
    /// <param name="broken">Whether the compositor broke it.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool EndsTheSession(Exception error, bool broken) => broken && error is IOException or SocketException;

    /// <summary>Tells whether the compositor takes a step, so that it cannot once it broke the connection.</summary>
    /// <param name="act">The step.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsFromCompositor(Act act) => act is not (Act.Manage or Act.Frames or Act.Show or Act.Draw);

    /// <summary>Takes one step.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    private static void Take(WaylandWindowHarness harness, Step step)
    {
        var compositor = harness.Compositor;
        switch (step.Act)
        {
            case Act.Manage:
            {
                Manage(harness.Window, step);
                break;
            }

            case Act.Press when compositor.IdOf("wl_pointer") != 0:
            {
                Press(compositor, step);
                break;
            }

            case Act.Type when compositor.IdOf("wl_keyboard") != 0:
            {
                Type(compositor, step);
                break;
            }

            case Act.Frames:
            {
                Frames(harness.Window, step);
                break;
            }

            case Act.Show:
            {
                IDmabufWindow frames = harness.Window;
                var free = frames.TakeFreeFrame();
                frames.ShowFrame(step.Way % (1 + 1) == 0 && free >= 0 ? free : step.Detail % (MostFrames - 1));
                break;
            }

            case Act.Release:
            {
                Release(compositor, step);
                break;
            }

            case Act.Configure:
            {
                Configure(compositor, step);
                break;
            }

            case Act.Draw:
            {
                // Reading first lets the window notice a connection that has ended.
                harness.Window.PumpEvents(0);
                using var pass = harness.Window.Backend.BeginFrame();
                pass.Clear((uint)step.Way);
                break;
            }

            case Act.Break:
            {
                Break(compositor, step);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Has the shell size the window, or the output change its scale.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Configure(FakeWaylandCompositor compositor, Step step)
    {
        if (step.Detail % (1 + 1) == 0 && compositor.IdOf("wl_output") != 0)
        {
            compositor.SendOutputScale(step.Way % (1 + 1 + 1));
            compositor.SendEvent("wl_output", step.Way % MostFrames, 0);
            return;
        }

        compositor.SendConfigure(Side * (step.Way % (1 + 1)), Side * (step.Detail % (1 + 1 + 1)), [(uint)(step.Way % MostFrames)]);
        compositor.SendEvent("xdg_toplevel", step.Way % MostFrames, 0, 0, 0);
    }

    /// <summary>Releases a buffer, or names one the window never made.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Release(FakeWaylandCompositor compositor, Step step)
    {
        compositor.SendTo((uint)(step.Detail % (1 + 1) == 0 ? 0 : step.Way + Details), step.Detail % (1 + 1 + 1));
        compositor.SendTo(uint.MaxValue - (uint)step.Way, 0);
        if (compositor.IdOf("wl_buffer") != 0)
        {
            compositor.SendEvent("wl_buffer", step.Way % (1 + 1));
        }
    }

    /// <summary>Has the app read the window's state and ask the shell for something.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    private static void Manage(WaylandWindow window, Step step)
    {
        window.Show();
        _ = window.Dmabuf;
        _ = window.ClientSize;
        _ = window.IsMaximized;
        _ = window.HasSystemFrame;
        _ = window.NativeHandle;
        _ = window.ScreenOrigin;
        _ = window.PickPaths(new(string.Empty, null, false, false, "Open"));
        switch (step.Way % (1 + 1 + 1 + 1 + 1 + 1 + 1 + 1))
        {
            case 0:
            {
                window.SetMaximized(step.Detail % (1 + 1) == 0);
                break;
            }

            case 1:
            {
                window.BeginMove();
                break;
            }

            case 1 + 1:
            {
                window.BeginResize((WindowEdges)(step.Detail % MostSteps));
                break;
            }

            case 1 + 1 + 1:
            {
                window.Minimize();
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                window.AskToClose();
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                var width = Side * ((step.Detail % (1 + 1 + 1)) - 1);
                var height = Side * (step.Way % (1 + 1 + 1));

                // Asking for the size the window already has changes nothing.
                window.SetSize(width, height);
                window.SetSize(width, height);
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                window.SetFullScreen(step.Detail % (1 + 1) == 0);
                break;
            }

            default:
            {
                window.SetCursor((PointerCursor)(step.Detail % (1 + 1)));
                break;
            }
        }
    }

    /// <summary>Moves the pointer onto the window and presses or releases a button.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Press(FakeWaylandCompositor compositor, Step step)
    {
        compositor.SendPointer(0, step.Way, (int)compositor.IdOf("wl_surface"), step.Detail << (1 + 1 + 1), step.Way << (1 + 1 + 1));
        compositor.SendPointer(1 + 1 + 1, step.Detail + 1, 0, LeftButton, step.Way % (1 + 1));
    }

    /// <summary>Gets the numbers of a modifiers event: a serial, the held, latched and locked modifiers, and the layout group.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The numbers.</returns>
    private static uint[] Modifiers(Step step) =>
    [
        (uint)step.Way,
        (uint)(step.Detail % MostSteps),
        (uint)(step.Way % (1 + 1)) * Stride,
        (uint)(step.Detail % (1 + 1 + 1)),
        (uint)(step.Detail % (1 + 1)),
    ];

    /// <summary>Sends keyboard focus, modifiers and keys as a compositor shapes them.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Type(FakeWaylandCompositor compositor, Step step)
    {
        switch (step.Way % (1 + 1 + 1 + 1))
        {
            case 0:
            {
                compositor.SendKeyboard(1 + 1 + 1 + 1, Modifiers(step));
                break;
            }

            case 1:
            {
                compositor.SendKeyboard(1 + (step.Detail % (1 + 1)), (uint)step.Way, compositor.IdOf("wl_surface"), 0);
                break;
            }

            default:
            {
                var code = step.Way % (1 + 1) == 0 ? (uint)step.Detail : new[] { WaylandSampleKeymap.QCode, WaylandSampleKeymap.ZCode, WaylandSampleKeymap.PadCode }[step.Detail % (1 + 1 + 1)];
                compositor.SendKeyboard(1 + 1 + 1, (uint)step.Way, 0, code, (uint)(step.Way % (1 + 1 + 1) == 0 ? 0 : 1));
                break;
            }
        }
    }

    /// <summary>Hands the window new frames, and closes the ones it does not take.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    private static void Frames(WaylandWindow window, Step step)
    {
        IDmabufWindow target = window;
        var frames = new DmabufFrame[step.Detail % (MostFrames + 1)];
        for (var i = 0; i < frames.Length; i++)
        {
            frames[i] = new(WaylandNative.MemfdCreate("hyperpresentation-fuzz-frame", 0), Side, Side, Stride, 0);
        }

        if (target.SetFrames(frames))
        {
            return;
        }

        foreach (var frame in frames)
        {
            _ = WaylandNative.Close(frame.Descriptor);
        }
    }

    /// <summary>Breaks the session with a protocol error or by going away.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Break(FakeWaylandCompositor compositor, Step step)
    {
        switch (step.Way % (1 + 1 + 1))
        {
            case 0:
            {
                compositor.SendError((uint)step.Detail, (uint)step.Way, Encoding.UTF8.GetString("broken"u8));
                break;
            }

            case 1:
            {
                compositor.SendTo(1, 1 + (step.Detail % (1 + 1)), (uint)step.Way);
                break;
            }

            default:
            {
                if (step.Detail % (1 + 1) == 0)
                {
                    compositor.SendRaw([(byte)step.Way, 0]);
                }

                compositor.Disconnect();
                break;
            }
        }
    }

    /// <summary>How a session is set up.</summary>
    /// <param name="Options">What the compositor offers.</param>
    /// <param name="Chance">Chooses the rarer settings.</param>
    private sealed record Setup(FakeWaylandOptions Options, int Chance);

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Way">Chooses how.</param>
    /// <param name="Detail">Chooses the rest.</param>
    private sealed record Step(Act Act, int Way, int Detail);
}
