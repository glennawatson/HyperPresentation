// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Runs an X11 window against other programs that send it any events, messages, properties and selection answers, while the app
/// draws, changes the window and uses the clipboard. Nothing may throw.
/// </summary>
[NotInParallel]
public sealed class X11SessionFuzzTests
{
    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 25;

    /// <summary>The numbers in one step.</summary>
    private const int Numbers = 5;

    /// <summary>The largest number a step often carries.</summary>
    private const int Near = 700;

    /// <summary>The ways a step of one kind is taken.</summary>
    private const int Ways = 12;

    /// <summary>The first X event type a window can be sent.</summary>
    private const int FirstEvent = 2;

    /// <summary>One past the last X event type before the generic ones.</summary>
    private const int Events = 35;

    /// <summary>One past the last key code and button.</summary>
    private const int Codes = 256;

    /// <summary>The key code of the first of a row of letter keys.</summary>
    private const int FirstLetterKey = 38;

    /// <summary>The letter keys in that row.</summary>
    private const int LetterKeys = 9;

    /// <summary>One past the last mix of modifier and button state bits.</summary>
    private const int StateMasks = 8192;

    /// <summary>The place of the drag protocol's version in the enter message.</summary>
    private const int VersionShift = 24;

    /// <summary>The last Unicode scalar value.</summary>
    private const uint MostScalar = 0x10FFFF;

    /// <summary>The selection a drag's data is asked from.</summary>
    private const string DragSelection = "XdndSelection";

    /// <summary>The root property a desktop keeps its settings in.</summary>
    private const string Resources = "RESOURCE_MANAGER";

    /// <summary>The X input event types: key, button and motion.</summary>
    private static readonly int[] Inputs = [2, 3, 4, 5, 6];

    /// <summary>The messages other programs send.</summary>
    private static readonly string[] Messages = ["XdndEnter", "XdndPosition", "XdndStatus", "XdndLeave", "XdndDrop", "XdndFinished", "WM_PROTOCOLS", "_NET_WM_STATE"];

    /// <summary>The kinds of data other programs offer and ask for.</summary>
    private static readonly string[] Types = ["text/uri-list", "UTF8_STRING", "TARGETS", "text/plain", "WM_DELETE_WINDOW", "image/png", "STRING"];

    /// <summary>The names of the window's states.</summary>
    private static readonly string[] States = ["_NET_WM_STATE_FULLSCREEN", "_NET_WM_STATE_MAXIMIZED_HORZ", "_NET_WM_STATE_MAXIMIZED_VERT", "_NET_WM_STATE_HIDDEN"];

    /// <summary>What a step does.</summary>
    private enum Act
    {
        /// <summary>A key, button or motion event.</summary>
        Input = 0,

        /// <summary>A size.</summary>
        Configure = 1,

        /// <summary>An event carrying nothing but its type.</summary>
        Plain = 2,

        /// <summary>A message from another program.</summary>
        Message = 3,

        /// <summary>A property on the window or the screen.</summary>
        Property = 4,

        /// <summary>Another program takes or asks for a selection.</summary>
        Selection = 5,

        /// <summary>The app draws a frame.</summary>
        Draw = 6,

        /// <summary>The app changes the window.</summary>
        Window = 7,

        /// <summary>Another program drags something over the window.</summary>
        Drag = 8,

        /// <summary>The app pastes what another program holds.</summary>
        Paste = 9,
    }

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, (int)Act.Drag].Select(static act => (Act)act)), (FuzzCounts.Rare, Gen.Const(Act.Paste))),
        Gen.Int[0, Ways - 1],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Near]), (FuzzCounts.Rare, Gen.Int[0, int.MaxValue])).Array[Numbers],
        Gen.String[Gen.Char["ab :/%\r\n#é.Xft dpi\t0123456789"], 0, Ways + Ways],
        Gen.Enum<PeerSelectionMode>(),
        static (act, way, numbers, text, answer) => new Step(act, way, numbers, text, answer));

    /// <summary>Verifies any key symbol, button and state bits map to a key, text, button and scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeySymbolAndButton_AreMapped()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("X11 is on Linux.");
        }

        var symbol = Gen.OneOf(Gen.UInt[0, StateMasks], Gen.UInt[0x0100_0000, 0x0111_0000], Gen.UInt);
        var checkedCases = 0;
        Gen.Select(symbol, Gen.OneOf(Gen.UInt[0, Ways], Gen.UInt), Gen.UInt).Sample(
            (key, button, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var mapped = X11Input.ToKey(key);
                var scalar = X11Input.ToScalar(key);
                var held = X11Input.ToHeldButtons(state);
                var pressed = X11Input.ToButton(button);
                var wheel = X11Input.ToWheel(button);
                return Enum.IsDefined(mapped)
                    && scalar <= MostScalar
                    && Enum.IsDefined(X11Input.ToModifiers(state) & KeyModifiers.Shift)
                    && (pressed == PointerButtons.None || wheel == default)
                    && (held & ~(PointerButtons.Left | PointerButtons.Middle | PointerButtons.Right)) == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any text a server holds, and any display name, is read without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyServerText_IsRead()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("X11 is on Linux.");
        }

        var checkedCases = 0;
        var resources = Gen.String[Gen.Char["Xft.dpi: \t\r\n0123456789eé-"], 0, Codes];

        // A name without a host is looked for on this machine only, so no name is looked up.
        var name = Gen.OneOf(Gen.Const((string?)null), Gen.String[Gen.Char["abc/.0"], 0, Ways].Select(static text => (string?)$":987{text}"));
        Gen.Select(resources, name, Gen.Int, Gen.Int, Gen.Int).Sample(
            (text, display, translated, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var dpi = X11Resources.ReadDpi(Encoding.UTF8.GetBytes(text));
                using var none = new EnvironmentVariableScope("DISPLAY", null);
                var opened = X11Display.Open(display);
                X11Display.Close(opened);
                var drawn = X11Display.PutImage(opened, default, 0, default);
                var succeeded = X11Property.Succeeded(translated, x);
                var origin = translated != 0 ? new ScreenPoint(x, y) : default;
                return !double.IsNaN(dpi) && opened == 0 && !drawn && succeeded == (translated == 0 && x != 0) && X11Display.OriginOf(translated, x, y) == origin;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a window opened with either way of drawing answers any request about it, and can be let go of twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindow_AnswersAboutItself()
    {
        using var probe = await X11WindowHarness.StartAsync();
        using var server = new EnvironmentVariableScope("DISPLAY", probe.Name);
        var checkedCases = 0;
        Gen.Select(Gen.Enum<RenderBackendPreference>(), Gen.Int[0, 1 + 1 + 1 + 1], Gen.Bool, Gen.Int[-Near, Near], Gen.Int[-Near, Near]).Sample(
            (preference, opening, maximized, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bridge = new RecordingAccessibilityBridge();
                if (opening == 1 + 1 + 1)
                {
                    // A window that never opened and one nobody lets go of are left to the collector, which closes their connections.
                    return Unreachable(preference, bridge, $":987.{width}") && Forget(probe.Name);
                }

                var window = opening switch
                {
                    0 => new X11Window(preference, bridge),
                    1 => new X11Window(preference, bridge, VulkanContext.TryCreate(forWindow: true)),
                    1 + 1 => new X11Window(preference, bridge, null, probe.Name),
                    _ => WithoutDrivers(preference, bridge),
                };
                window.SetSize(width, height);
                window.SetMaximized(maximized);
                window.Raise();
                window.Show();
                window.PumpEvents(0);

                // The server places the window, so only asking is checked.
                _ = window.ScreenOrigin;
                _ = window.IsMaximized;
                var answered = window.ClientSize.Width >= 0
                    && window.Scale > 0
                    && window.NativeHandle != 0
                    && ReferenceEquals(window.Accessibility, bridge)
                    && (window.PickPaths(new("/", null, false, false, "Pick")) is null) == (DBusAddress.Session() is null);

                // A follower may let go of the window while it hands on events.
                using var following = window.Events.SubscribeSafe(
                    _ =>
                    {
                        if (maximized)
                        {
                            window.Close();
                        }
                    },
                    static error => throw new InvalidOperationException("A window signal failed.", error));
                window.SetSize(height + 1, width + 1);
                window.RequestFrame();
                window.PumpEvents(1);
                window.Close();
                window.Dispose();
                return answered;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies frames of any size, empty ones included, are put on a window or passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameSize_IsPresentedOrPassedOver()
    {
        using var probe = await X11WindowHarness.StartAsync();
        var checkedCases = 0;
        var side = Gen.OneOf(Gen.Const(0), Gen.Int[1, Near]);
        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, probe.Name);
        window.Show();
        Gen.Select(side, side, Gen.UInt).Sample(
            (width, height, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                window.Backend.Resize(new(width, height));
                using (var pass = window.Backend.BeginFrame())
                {
                    pass.Clear(color);
                }

                window.PumpEvents(0);
                return window.NativeHandle != 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any session of events from other programs and calls from the app runs without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_WithAnyEvents_DoesNotFail()
    {
        using var probe = await X11WindowHarness.StartAsync();
        var name = probe.Name;
        var checkedCases = 0;
        await Steps.Array[1, MostSteps].SampleAsync(
            async steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = await X11WindowHarness.StartAsync();
                var owned = false;
                foreach (var step in steps)
                {
                    owned |= step.Act is Act.Selection or Act.Drag or Act.Paste;
                    await Take(harness, step, owned);
                    harness.Window.PumpEvents(0);
                    harness.Peer.AnswerPending(step.Answer, step.Text);
                    harness.Pump();
                }

                return harness.Name == name;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Opens a window on a server that cannot be reached.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="bridge">The bridge.</param>
    /// <param name="name">The server's name.</param>
    /// <returns>Whether it was refused.</returns>
    private static bool Unreachable(RenderBackendPreference preference, RecordingAccessibilityBridge bridge, string name)
    {
        try
        {
            using var window = new X11Window(preference, bridge, null, name);
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return true;
        }
    }

    /// <summary>Opens a window on the server the environment names, with no Vulkan driver to draw with.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="bridge">The bridge.</param>
    /// <returns>The window.</returns>
    private static X11Window WithoutDrivers(RenderBackendPreference preference, RecordingAccessibilityBridge bridge)
    {
        using var drivers = new EnvironmentVariableScope("VK_DRIVER_FILES", "/nonexistent/hyperpresentation-icd.json");
        using var icds = new EnvironmentVariableScope("VK_ICD_FILENAMES", "/nonexistent/hyperpresentation-icd.json");
        return new(preference, bridge);
    }

    /// <summary>Opens a window that nothing lets go of.</summary>
    /// <param name="name">The server's name.</param>
    /// <returns>Whether it opened.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Forget(string name) => new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, name).NativeHandle != 0;

    /// <summary>Picks the key or button of an input: a small number, which is what buttons and wheels are, a letter key, or any code.</summary>
    /// <param name="kind">Chooses which of the three.</param>
    /// <param name="number">Chooses within it.</param>
    /// <returns>The key code or button.</returns>
    private static int Detail(int kind, int number) => (kind % (1 + 1 + 1)) switch
    {
        0 => number % Ways,
        1 => FirstLetterKey + (number % LetterKeys),
        _ => number % Codes,
    };

    /// <summary>Takes one step.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    /// <param name="owned">Whether another program may hold a selection.</param>
    /// <returns>A task.</returns>
    private static async Task Take(X11WindowHarness harness, Step step, bool owned)
    {
        if (step.Act == Act.Paste)
        {
            await Paste(harness, step);
            return;
        }

        var peer = harness.Peer;
        var target = (nint)harness.Window.NativeHandle;
        var numbers = step.Numbers;
        switch (step.Act)
        {
            case Act.Input:
            {
                // Half the time no modifiers, so that keys type.
                var detail = Detail(numbers[0], numbers[1 + 1 + 1]);
                var state = (numbers[1] & 1) == 0 ? 0 : numbers[1 + 1] % StateMasks;
                peer.SendInput(target, new(Inputs[step.Way % Inputs.Length], numbers[0] % Near, numbers[1] % Near, (uint)state, (uint)detail));
                break;
            }

            case Act.Configure:
            {
                peer.SendConfigure(target, numbers[0] % Near, numbers[1] % Near);
                break;
            }

            case Act.Plain:
            {
                peer.SendPlain(target, FirstEvent + (numbers[0] % (Events - FirstEvent)));
                break;
            }

            case Act.Drag:
            {
                Drag(harness, step);
                break;
            }

            case Act.Message:
            {
                Message(peer, target, step);
                break;
            }

            case Act.Property:
            {
                Property(peer, target, step);
                _ = harness.Window.IsMaximized;
                break;
            }

            case Act.Selection:
            {
                HoldClipboard(harness, step);
                Selection(peer, step);
                break;
            }

            default:
            {
                Use(harness, step, owned);
                break;
            }
        }
    }

    /// <summary>Pastes what another program holds, while it answers, or does not, on a thread of its own.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    /// <returns>A task.</returns>
    private static async Task Paste(X11WindowHarness harness, Step step)
    {
        harness.Peer.OwnSelection("CLIPBOARD");
        using var pasted = new CancellationTokenSource();
        var answering = Task.Run(() =>
        {
            while (!pasted.IsCancellationRequested)
            {
                harness.Peer.AnswerPending(step.Answer, step.Text);
                _ = pasted.Token.WaitHandle.WaitOne(1);
            }
        });
        _ = harness.Window.GetClipboardText();
        await pasted.CancelAsync();
        await answering;
    }

    /// <summary>Drags something over the window as another program does, and drops it or leaves.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    private static void Drag(X11WindowHarness harness, Step step)
    {
        var peer = harness.Peer;
        var target = (nint)harness.Window.NativeHandle;
        var numbers = step.Numbers;
        var uriList = peer.Atom(Types[0]);
        var offered = numbers[0] % (1 + 1 + 1);
        peer.OwnSelection(DragSelection);
        peer.SetOwnAtoms("XdndTypeList", offered == 1 ? [uriList] : [peer.Atom(Types[1])]);

        // The second value holds the protocol version above its flag for a longer list of types.
        var flags = ((long)(numbers[1] % Ways) << VersionShift) | (uint)(numbers[1 + 1] % (1 + 1));

        // A source that lists its types nowhere is the window itself.
        peer.SendMessage(target, new("XdndEnter", offered == 1 + 1 ? target : peer.Window, flags, offered == 0 ? uriList : 0, 0, 0));
        peer.SendMessage(target, new("XdndPosition", peer.Window, 0, numbers[1 + 1 + 1], 0, 0));
        peer.SendMessage(target, new(step.Way % (1 + 1 + 1) == 0 ? "XdndLeave" : "XdndDrop", peer.Window, 0, 0, 0, 0));
        var files = numbers[1 + 1 + 1 + 1] % (1 + 1) == 0 ? $"file:///tmp/{Uri.EscapeDataString(step.Text)}\r\n" : step.Text;
        for (var turn = 0; turn < Ways; turn++)
        {
            harness.Window.PumpEvents(1);
            peer.AnswerPending(step.Answer, files);
        }
    }

    /// <summary>Sends a message as another program does, for a drag or the window manager.</summary>
    /// <param name="peer">The other programs.</param>
    /// <param name="target">The window.</param>
    /// <param name="step">The step.</param>
    private static void Message(X11Peer peer, nint target, Step step)
    {
        var numbers = step.Numbers;
        var message = Messages[step.Way % Messages.Length];

        // A drag names its source first and then what it offers; the window manager names what it asks by atom.
        var first = message == "WM_PROTOCOLS" ? peer.Atom(Types[numbers[0] % Types.Length]) : peer.Window;
        var third = numbers[1] % (1 + 1) == 0 ? peer.Atom(Types[numbers[1 + 1] % Types.Length]) : numbers[1 + 1];
        peer.SendMessage(target, new(message, first, numbers[1], third, numbers[1 + 1 + 1], numbers[1 + 1 + 1 + 1]));
    }

    /// <summary>Sets a property as a window manager, a desktop or a drag source does.</summary>
    /// <param name="peer">The other programs.</param>
    /// <param name="target">The window.</param>
    /// <param name="step">The step.</param>
    private static void Property(X11Peer peer, nint target, Step step)
    {
        var numbers = step.Numbers;
        switch (step.Way % (1 + 1 + 1 + 1 + 1))
        {
            case 0:
            {
                long[] states = [.. numbers.Take(numbers[0] % Numbers).Select(value => (long)peer.Atom(States[value % States.Length]))];
                peer.SetAtoms(target, "_NET_WM_STATE", states);
                break;
            }

            case 1:
            {
                peer.SetRootText(Resources, $"Xft.dpi:\t{step.Text}{numbers[0] % Near}\n{step.Text}");
                break;
            }

            case 1 + 1:
            {
                peer.SetRootNumbers(Resources, [.. numbers.Select(static value => (long)value)]);
                break;
            }

            case 1 + 1 + 1:
            {
                peer.RemoveRootProperty(Resources);
                break;
            }

            default:
            {
                peer.SetOwnAtoms("XdndTypeList", [.. numbers.Select(value => (long)peer.Atom(Types[value % Types.Length]))]);
                break;
            }
        }
    }

    /// <summary>Has the window hold the clipboard while another program asks for it, some of the time.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    private static void HoldClipboard(X11WindowHarness harness, Step step)
    {
        if ((step.Way & 1) == 0)
        {
            return;
        }

        harness.Window.SetClipboardText((step.Way & (1 + 1)) == 0 ? string.Empty : step.Text);
        harness.Window.PumpEvents(0);
    }

    /// <summary>Has another program take a selection or ask for one.</summary>
    /// <param name="peer">The other programs.</param>
    /// <param name="step">The step.</param>
    private static void Selection(X11Peer peer, Step step)
    {
        var selection = step.Numbers[0] % (1 + 1) == 0 ? "CLIPBOARD" : DragSelection;
        if (step.Way % (1 + 1) == 0)
        {
            peer.OwnSelection(selection);
        }
        else
        {
            peer.RequestSelection(selection, Types[step.Numbers[1] % Types.Length], step.Way % (1 + 1 + 1) == 0 ? null : "HYPERPRESENTATION_FUZZ");
        }
    }

    /// <summary>Has the app draw, change the window or use the clipboard.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    /// <param name="owned">Whether another program may hold the clipboard.</param>
    private static void Use(X11WindowHarness harness, Step step, bool owned)
    {
        var window = harness.Window;
        var numbers = step.Numbers;
        if (step.Act == Act.Draw)
        {
            using var pass = window.Backend.BeginFrame();
            pass.Clear((uint)numbers[0]);
            pass.FillRect(new(numbers[1], numbers[1 + 1], Near, Near), (uint)step.Way);
            return;
        }

        switch (step.Way % Ways)
        {
            case 0:
            {
                window.SetTitle(step.Text);
                break;
            }

            case 1:
            {
                window.SetFullScreen(numbers[0] % (1 + 1) == 0);
                break;
            }

            case 1 + 1:
            {
                window.SetCursor((PointerCursor)(numbers[0] % Ways));
                break;
            }

            case 1 + 1 + 1:
            {
                window.SetSize((numbers[0] % Near) - 1, (numbers[1] % Near) - 1);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                window.RequestFrame();
                window.Wake();
                window.Show();
                break;
            }

            case 1 + 1 + 1 + 1 + 1 when !owned:
            {
                // Reading waits for the holder's answer, which only the window itself can give while nothing else holds it.
                _ = window.GetClipboardText();
                break;
            }

            default:
            {
                window.SetClipboardText(step.Text);
                break;
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Way">Chooses how.</param>
    /// <param name="Numbers">The numbers it carries.</param>
    /// <param name="Text">The text it carries.</param>
    /// <param name="Answer">How a waiting request for a selection is answered.</param>
    private sealed record Step(Act Act, int Way, int[] Numbers, string Text, PeerSelectionMode Answer);
}
