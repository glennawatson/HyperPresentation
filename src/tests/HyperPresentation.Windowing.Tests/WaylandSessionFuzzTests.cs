// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Runs a Wayland window against a compositor in the test that offers any mix of protocols and sends any events, while the app
/// draws, changes the window and uses the clipboard. Nothing may throw.
/// </summary>
[NotInParallel]
public sealed class WaylandSessionFuzzTests
{
    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 25;

    /// <summary>The numbers in one event.</summary>
    private const int Numbers = 5;

    /// <summary>The largest number an event often carries.</summary>
    private const int Near = 700;

    /// <summary>The number of fixed-point parts in one.</summary>
    private const int FixedStep = 256;

    /// <summary>One past the last pointer event.</summary>
    private const int PointerEvents = 10;

    /// <summary>The seat capability bits of a pointer and a keyboard.</summary>
    private const uint PointerAndKeyboard = 3;

    /// <summary>One past the last keyboard event after the keymap.</summary>
    private const int KeyboardEvents = 6;

    /// <summary>The way of changing the window that closes it.</summary>
    private const int CloseWay = KeyboardEvents - 1;

    /// <summary>The motion event of wl_pointer.</summary>
    private const int PointerMotion = 2;

    /// <summary>The button event of wl_pointer.</summary>
    private const int PointerButton = 3;

    /// <summary>The axis event of wl_pointer.</summary>
    private const int PointerAxis = 4;

    /// <summary>The evdev code of the left button.</summary>
    private const int LeftButton = 0x110;

    /// <summary>The kinds of text a clipboard or a drag offers.</summary>
    private static readonly string[] MimeTypes = ["text/uri-list", "text/plain;charset=utf-8", "text/plain", "UTF8_STRING", "image/png", string.Empty];

    /// <summary>The interfaces events the window has no use for are sent to.</summary>
    private static readonly string[] Objects = ["wl_shm", "wl_output", "wl_seat", "wl_pointer", "wl_keyboard", "xdg_toplevel", "wl_surface", "wl_data_device"];

    /// <summary>What a step does.</summary>
    private enum Act
    {
        /// <summary>A pointer event.</summary>
        Pointer = 0,

        /// <summary>A keyboard event.</summary>
        Keyboard = 1,

        /// <summary>A keyboard layout.</summary>
        Keymap = 2,

        /// <summary>The shell sizes the window.</summary>
        Configure = 3,

        /// <summary>A scale.</summary>
        Scale = 4,

        /// <summary>A clipboard or a drag from another program.</summary>
        Offer = 5,

        /// <summary>Another program reads or takes the app's clipboard.</summary>
        Source = 6,

        /// <summary>The app uses the clipboard.</summary>
        Clipboard = 7,

        /// <summary>The app draws a frame.</summary>
        Draw = 8,

        /// <summary>The app changes the window.</summary>
        Window = 9,

        /// <summary>The compositor changes what it offers or sends an event with no use.</summary>
        Compositor = 10,
    }

    /// <summary>Gets what the compositor offers.</summary>
    private static Gen<FakeWaylandOptions> Offers { get; } = Gen.Select(
        Gen.Select(Gen.Int[1, Near], Gen.Int[1, Near]),
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool),
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool),
        static (size, first, second) => new FakeWaylandOptions
        {
            Width = size.Item1,
            Height = size.Item2,
            HasSeat = first.Item1,
            HasDataDevice = first.Item2,
            HasOutput = first.Item3,
            HasFractionalScale = first.Item4,
            HasDecoration = second.Item1,
            HasExporter = second.Item2,
            HasCursorShapes = second.Item3,
            KeepBuffers = second.Item4,
        });

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Act.Pointer, Act.Keyboard, Act.Draw)), (FuzzCounts.Rare, Gen.Enum<Act>())),
        Gen.Int[0, PointerEvents * KeyboardEvents],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Near]), (FuzzCounts.Rare, Gen.Int[0, int.MaxValue])).Array[Numbers],
        Gen.String[Gen.Char["ab :/%\r\n#éfile"], 0, PointerEvents * KeyboardEvents],
        static (act, way, numbers, text) => new Step(act, way, numbers, text));

    /// <summary>Verifies any session with a compositor offering anything runs without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_WithAnyCompositor_DoesNotFail()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }

        var checkedCases = 0;
        Gen.Select(Offers, Steps.Array[1, MostSteps]).Sample(
            (offers, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = WaylandWindowHarness.Start(offers);
                foreach (var step in steps)
                {
                    Take(harness, step);
                    harness.Window.PumpEvents(0);

                    // Closing disposes the window, which ends the session.
                    if (step.Act != Act.Window || step.Way % KeyboardEvents is not CloseWay)
                    {
                        continue;
                    }

                    harness.Window.PumpEvents(0);
                    return true;
                }

                return harness.Flush();
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Takes one step.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    private static void Take(WaylandWindowHarness harness, Step step)
    {
        var compositor = harness.Compositor;
        var first = step.Numbers[0];
        switch (step.Act)
        {
            case Act.Pointer when compositor.IdOf("wl_pointer") != 0:
            {
                Pointer(compositor, step);
                break;
            }

            case Act.Keyboard when compositor.IdOf("wl_keyboard") != 0:
            {
                compositor.SendKeyboard(1 + (step.Way % (KeyboardEvents - 1)), [.. step.Numbers.Select(static value => (uint)value)]);
                break;
            }

            case Act.Keymap when compositor.IdOf("wl_keyboard") != 0:
            {
                var sample = WaylandSampleKeymap.Text;
                compositor.SendKeymap(string.Concat(sample.AsSpan(0, first % (sample.Length + 1)), step.Text), (uint)(step.Way % (1 + 1)));
                break;
            }

            case Act.Configure:
            {
                compositor.SendConfigure(first % Near, step.Numbers[1] % Near, [.. step.Numbers.Skip(1 + 1).Select(static value => (uint)value % PointerEvents)]);
                break;
            }

            case Act.Scale:
            {
                Scale(compositor, step);
                break;
            }

            case Act.Offer:
            {
                Offer(compositor, step);
                break;
            }

            case Act.Source when compositor.IdOf("wl_data_source") != 0:
            {
                Source(compositor, step);
                break;
            }

            case Act.Clipboard or Act.Draw or Act.Window:
            {
                Use(harness, step);
                break;
            }

            case Act.Compositor:
            {
                Report(compositor, step);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Has the app use the clipboard, draw or change the window.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    private static void Use(WaylandWindowHarness harness, Step step)
    {
        switch (step.Act)
        {
            case Act.Clipboard when step.Way % (1 + 1) == 0:
            {
                harness.Window.SetClipboardText(step.Text);
                break;
            }

            case Act.Clipboard:
            {
                _ = harness.Window.GetClipboardText();
                break;
            }

            case Act.Draw:
            {
                using var pass = harness.Window.Backend.BeginFrame();
                pass.Clear((uint)step.Numbers[0]);
                pass.FillRect(new(step.Numbers[1], step.Numbers[1 + 1], Near, Near), (uint)step.Way);
                break;
            }

            default:
            {
                Change(harness, step);
                break;
            }
        }
    }

    /// <summary>Sends a pointer event.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Pointer(FakeWaylandCompositor compositor, Step step)
    {
        var numbers = step.Numbers;
        var opcode = step.Way % PointerEvents;
        var button = LeftButton + (numbers[1] % (1 + 1 + 1 + 1));

        // Enter carries the serial, the surface and the place; motion a time and the place; a button a serial, a time, the button and its state.
        int[] values = opcode switch
        {
            0 => [numbers[0], (int)compositor.IdOf("wl_surface"), numbers[1] * FixedStep, numbers[1 + 1] * FixedStep],
            PointerMotion => [numbers[0], numbers[1] * FixedStep, numbers[1 + 1] * FixedStep],
            PointerButton => [numbers[0], numbers[0], button, numbers[1 + 1] % (1 + 1)],
            PointerAxis => [numbers[0], numbers[1] % (1 + 1), (numbers[1 + 1] - (Near >> 1)) * FixedStep],
            _ => [numbers[0], numbers[1], numbers[1 + 1], numbers[0]],
        };
        compositor.SendPointer(opcode, values);
    }

    /// <summary>Sends a scale or a decoration mode.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Scale(FakeWaylandCompositor compositor, Step step)
    {
        var value = step.Numbers[0];
        switch (step.Way % (1 + 1 + 1))
        {
            case 0 when compositor.IdOf("wl_output") != 0:
            {
                compositor.SendOutputScale(value % PointerEvents);
                break;
            }

            case 1 when compositor.IdOf("wp_fractional_scale_v1") != 0:
            {
                compositor.SendPreferredScale((uint)value);
                break;
            }

            case 1 + 1 when compositor.IdOf("zxdg_toplevel_decoration_v1") != 0:
            {
                compositor.SendDecorationMode((uint)value % PointerEvents);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Offers a clipboard or a drag from another program, or ends one.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Offer(FakeWaylandCompositor compositor, Step step)
    {
        if (compositor.IdOf("wl_data_device") == 0)
        {
            return;
        }

        var mime = MimeTypes[step.Numbers[0] % MimeTypes.Length];
        switch (step.Way % PointerEvents)
        {
            case 0:
            {
                compositor.OfferClipboard(step.Text);
                break;
            }

            case 1:
            {
                compositor.ClearClipboard();
                break;
            }

            case 1 + 1:
            {
                compositor.DropDrag();
                break;
            }

            case 1 + 1 + 1:
            {
                compositor.LeaveDrag();
                break;
            }

            default:
            {
                compositor.StartDrag(mime, Dragged(step));

                // Half the drags are dropped at once, so what was dragged is read.
                if (step.Numbers[1 + 1] % (1 + 1) == 0)
                {
                    compositor.DropDrag();
                }

                break;
            }
        }
    }

    /// <summary>Picks what another program drags: files, nothing, or any text.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The text.</returns>
    private static string Dragged(Step step) => (step.Numbers[1] % (1 + 1 + 1)) switch
    {
        0 => $"file:///tmp/{Uri.EscapeDataString(step.Text)}\r\nfile:///tmp/b\r\n",
        1 => string.Empty,
        _ => step.Text,
    };

    /// <summary>Has another program read, abandon or take the app's clipboard.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Source(FakeWaylandCompositor compositor, Step step)
    {
        var mime = MimeTypes[step.Numbers[0] % MimeTypes.Length];
        switch (step.Way % (1 + 1 + 1))
        {
            case 0:
            {
                compositor.HangUpOnSource(mime);
                break;
            }

            case 1:
            {
                compositor.CancelSource();
                break;
            }

            default:
            {
                compositor.SendEvent("wl_data_source", step.Numbers[1] % KeyboardEvents, 0U);
                break;
            }
        }
    }

    /// <summary>Changes the window from the app's side.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    private static void Change(WaylandWindowHarness harness, Step step)
    {
        var window = harness.Window;
        switch (step.Way % KeyboardEvents)
        {
            case 0:
            {
                window.SetTitle(step.Text);
                break;
            }

            case 1:
            {
                window.SetFullScreen(step.Numbers[0] % (1 + 1) == 0);
                break;
            }

            case 1 + 1:
            {
                window.SetCursor((PointerCursor)(step.Numbers[0] % PointerEvents));
                break;
            }

            case 1 + 1 + 1:
            {
                window.SetSize(step.Numbers[0] % Near, step.Numbers[1] % Near);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                window.RequestFrame();
                window.Wake();
                break;
            }

            default:
            {
                window.Close();
                break;
            }
        }
    }

    /// <summary>Has the compositor change what it offers, ask something, or send an event the window has no use for.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Report(FakeWaylandCompositor compositor, Step step)
    {
        var value = (uint)step.Numbers[0];
        switch (step.Way % (1 + 1 + 1 + 1 + 1))
        {
            case 0 when compositor.IdOf("wl_seat") != 0:
            {
                // The seat may say again that it has what the window already took.
                compositor.SendCapabilities(value % PointerEvents);
                compositor.SendCapabilities(0);
                compositor.SendCapabilities(PointerAndKeyboard);
                compositor.SendCapabilities(PointerAndKeyboard);
                break;
            }

            case 1:
            {
                compositor.SendGlobalRemoved(value);
                break;
            }

            case 1 + 1:
            {
                compositor.SendClose();
                break;
            }

            case 1 + 1 + 1:
            {
                compositor.SendPing(value);
                break;
            }

            default:
            {
                var name = Objects[step.Numbers[1] % Objects.Length];
                if (compositor.IdOf(name) != 0)
                {
                    // A newer compositor sends events the window has never heard of.
                    compositor.SendEvent(name, PointerEvents + (step.Numbers[1 + 1] % KeyboardEvents), value, 0U);
                }

                break;
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Way">Chooses how.</param>
    /// <param name="Numbers">The numbers it carries.</param>
    /// <param name="Text">The text it carries.</param>
    private sealed record Step(Act Act, int Way, int[] Numbers, string Text)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Act} {Way} [{string.Join(',', Numbers)}] {Convert.ToHexString(Encoding.UTF8.GetBytes(Text))}";
    }
}
