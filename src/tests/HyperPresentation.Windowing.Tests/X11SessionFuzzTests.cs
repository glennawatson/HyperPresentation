// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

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

    /// <summary>The root property a desktop keeps its settings in.</summary>
    private const string Resources = "RESOURCE_MANAGER";

    /// <summary>The X input event types: key, button and motion.</summary>
    private static readonly int[] Inputs = [2, 3, 4, 5, 6];

    /// <summary>The messages other programs send.</summary>
    private static readonly string[] Messages = ["XdndEnter", "XdndPosition", "XdndStatus", "XdndLeave", "XdndDrop", "XdndFinished", "WM_PROTOCOLS", "_NET_WM_STATE"];

    /// <summary>The kinds of data other programs offer and ask for.</summary>
    private static readonly string[] Types = ["text/uri-list", "UTF8_STRING", "TARGETS", "text/plain", "WM_DELETE_WINDOW", "image/png"];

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
    }

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Enum<Act>(),
        Gen.Int[0, Ways - 1],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Near]), (FuzzCounts.Rare, Gen.Int[0, int.MaxValue])).Array[Numbers],
        Gen.String[Gen.Char["ab :/%\r\n#é.Xft dpi\t0123456789"], 0, Ways + Ways],
        Gen.Enum<PeerSelectionMode>(),
        static (act, way, numbers, text, answer) => new Step(act, way, numbers, text, answer));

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
                    owned |= step.Act == Act.Selection;
                    Take(harness, step, owned);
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

    /// <summary>Takes one step.</summary>
    /// <param name="harness">The window and the other programs.</param>
    /// <param name="step">The step.</param>
    /// <param name="owned">Whether another program may hold a selection.</param>
    private static void Take(X11WindowHarness harness, Step step, bool owned)
    {
        var peer = harness.Peer;
        var target = (nint)harness.Window.NativeHandle;
        var numbers = step.Numbers;
        switch (step.Act)
        {
            case Act.Input:
            {
                peer.SendInput(target, new(Inputs[step.Way % Inputs.Length], numbers[0] % Near, numbers[1] % Near, (uint)numbers[1 + 1], (uint)numbers[1 + 1 + 1] % Near));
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

            case Act.Message:
            {
                Message(peer, target, step);
                break;
            }

            case Act.Property:
            {
                Property(peer, target, step);
                break;
            }

            case Act.Selection:
            {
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

    /// <summary>Has another program take a selection or ask for one.</summary>
    /// <param name="peer">The other programs.</param>
    /// <param name="step">The step.</param>
    private static void Selection(X11Peer peer, Step step)
    {
        var selection = step.Numbers[0] % (1 + 1) == 0 ? "CLIPBOARD" : "XdndSelection";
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
                window.SetSize(1 + (numbers[0] % Near), 1 + (numbers[1] % Near));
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
