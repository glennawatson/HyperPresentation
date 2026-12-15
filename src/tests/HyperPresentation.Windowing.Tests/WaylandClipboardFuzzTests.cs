// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Copies, pastes and drags between a Wayland window and a compositor in the test, in any order and with any text. The window
/// must never fail, and must read back what it copied itself.
/// </summary>
[NotInParallel]
public sealed class WaylandClipboardFuzzTests
{
    /// <summary>The most steps in one session.</summary>
    private const int MostSteps = 16;

    /// <summary>The most characters of generated text.</summary>
    private const int MostText = 40;

    /// <summary>How many times a long text repeats a short one, to fill a pipe more than once.</summary>
    private const int LongRepeats = 8192;

    /// <summary>The number of different detail values.</summary>
    private const int Details = 24;

    /// <summary>The length of a text longer than the window pastes.</summary>
    private const int HugeText = 5 << 20;

    /// <summary>The most a paste reads before it stops.</summary>
    private const int MaxPasteBytes = 4 << 20;

    /// <summary>Why a test skips away from Linux.</summary>
    private const string LinuxOnly = "Wayland is on Linux.";

    /// <summary>The event of wl_data_device that moves a drag.</summary>
    private const int DeviceMotion = 3;

    /// <summary>The event of wl_data_device that enters a drag.</summary>
    private const int DeviceEnter = 1;

    /// <summary>The event of wl_data_device that names the clipboard.</summary>
    private const int DeviceSelection = 5;

    /// <summary>The event of wl_data_source that asks for the text.</summary>
    private const int SourceSend = 1;

    /// <summary>The kinds of content another program offers.</summary>
    private static readonly string[] MimeTypes = ["text/uri-list", "text/plain;charset=utf-8", "text/plain", "UTF8_STRING", "image/png"];

    /// <summary>What a step does.</summary>
    private enum Act
    {
        /// <summary>Another program copies text.</summary>
        Offer = 0,

        /// <summary>Another program empties the clipboard.</summary>
        Clear = 1,

        /// <summary>The app copies.</summary>
        Copy = 2,

        /// <summary>The app pastes.</summary>
        Paste = 3,

        /// <summary>Another program pastes what the app copied.</summary>
        Read = 4,

        /// <summary>Another program gives up half way through a paste, or takes the clipboard.</summary>
        Abandon = 5,

        /// <summary>A drag enters.</summary>
        Drag = 6,

        /// <summary>A drag drops or leaves.</summary>
        EndDrag = 7,

        /// <summary>Events that name offers and sources out of turn.</summary>
        Stray = 8,
    }

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Enum<Act>(),
        Gen.Int[0, Details - 1],
        Gen.String[Gen.Char["ab :/%\r\n#é€file."], 0, MostText],
        static (act, detail, text) => new Step(act, detail, text));

    /// <summary>Verifies any order of copying, pasting and dragging runs without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCopyingAndDragging_DoesNotFail()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
        }

        var checkedCases = 0;
        await Gen.Select(Steps.Array[1, MostSteps], Gen.Int[0, Details - 1]).SampleAsync(
            async (steps, setup) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var harness = WaylandWindowHarness.Start(new() { HasDataDevice = setup != 0, HasSeat = setup != 1 });
                string? copied = null;
                var held = harness.Flush();
                foreach (var step in steps)
                {
                    copied = step.Act switch
                    {
                        Act.Copy => Text(step),
                        Act.Offer or Act.Clear or Act.Abandon or Act.Stray => null,
                        _ => copied,
                    };
                    await TakeAsync(harness, step, copied is not null);
                    held &= harness.Flush();
                    held &= step.Act != Act.Paste || copied is null || setup <= 1 || harness.Window.GetClipboardText() == copied;
                }

                return held;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies copied text of any length, none included, reaches another program as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCopiedText_IsReadAsItWas()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
            return;
        }

        var checkedCases = 0;
        using var harness = WaylandWindowHarness.Start();
        await Gen.OneOf(Gen.Const(string.Empty), Gen.String[Gen.Char.AlphaNumeric, 1, LongRepeats]).SampleAsync(
            async copied =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                harness.Window.SetClipboardText(copied);
                _ = harness.Flush();
                var reading = Task.Run(() => harness.Compositor.ReadSource(MimeTypes[1]));
                _ = harness.PumpUntil(() => reading.IsCompleted);
                return (await reading ?? string.Empty) == copied;
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies another program's text is pasted whole, or up to the limit when it is longer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOfferedText_IsPastedUpToTheLimit()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxOnly);
            return;
        }

        var checkedCases = 0;
        var offered = Gen.OneOf(Gen.String[Gen.Char.AlphaNumeric, 1, LongRepeats], Gen.Int[MaxPasteBytes, HugeText].Select(static length => new string('x', length)));
        using var harness = WaylandWindowHarness.Start();
        offered.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                harness.Compositor.OfferClipboard(text);
                _ = harness.Flush();
                var pasted = harness.Window.GetClipboardText() ?? string.Empty;
                return text.Length < MaxPasteBytes ? pasted == text : pasted.Length >= MaxPasteBytes && text.StartsWith(pasted, StringComparison.Ordinal);
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Gets the text a step copies.</summary>
    /// <param name="step">The step.</param>
    /// <returns>The text, sometimes empty and sometimes longer than a pipe holds.</returns>
    private static string Text(Step step) => step.Detail switch
    {
        0 => string.Concat(Enumerable.Repeat(step.Text, LongRepeats)),
        1 + 1 => string.Empty,
        _ => step.Text,
    };

    /// <summary>Has another program copy, and sometimes pastes more than the window takes.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    private static void Offer(WaylandWindowHarness harness, Step step)
    {
        if (step.Detail != 1)
        {
            harness.Compositor.OfferClipboard(Text(step));
            return;
        }

        harness.Compositor.OfferClipboard(new(MimeTypes[0][0], HugeText));
        _ = harness.Flush();
        _ = harness.Window.GetClipboardText();
    }

    /// <summary>Drags content into the window: usually a list of files, sometimes nothing, loose text or another kind.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Drag(FakeWaylandCompositor compositor, Step step)
    {
        var files = (step.Detail % (1 + 1 + 1 + 1)) switch
        {
            0 => string.Empty,
            1 => step.Text,
            _ => $"file:///tmp/{Uri.EscapeDataString(step.Text)}\r\nfile:///tmp/b\r\n",
        };
        compositor.StartDrag(MimeTypes[step.Detail % (1 + 1 + 1) == 0 ? step.Detail % MimeTypes.Length : 0], files);
    }

    /// <summary>Takes one step.</summary>
    /// <param name="harness">The window and its compositor.</param>
    /// <param name="step">The step.</param>
    /// <param name="holds">Whether the app holds the clipboard, so that a paste from it is answered.</param>
    /// <returns>A task representing the step.</returns>
    private static async Task TakeAsync(WaylandWindowHarness harness, Step step, bool holds)
    {
        var compositor = harness.Compositor;
        var bound = compositor.IdOf("wl_data_device") != 0;
        switch (step.Act)
        {
            case Act.Offer when bound:
            {
                Offer(harness, step);
                break;
            }

            case Act.Clear when bound:
            {
                compositor.ClearClipboard();
                break;
            }

            case Act.Copy:
            {
                harness.Window.SetClipboardText(Text(step));
                break;
            }

            case Act.Paste:
            {
                _ = harness.Window.GetClipboardText();
                break;
            }

            case Act.Read when holds && bound:
            {
                var reading = Task.Run(() => compositor.ReadSource(MimeTypes[step.Detail % MimeTypes.Length]));
                _ = harness.PumpUntil(() => reading.IsCompleted);
                _ = await reading;
                break;
            }

            case Act.Abandon when compositor.IdOf("wl_data_source") != 0:
            {
                Abandon(compositor, step);
                break;
            }

            case Act.Drag when bound:
            {
                Drag(compositor, step);
                break;
            }

            case Act.EndDrag when bound:
            {
                End(compositor, step);
                break;
            }

            case Act.Stray when bound:
            {
                Stray(compositor, step);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Gives up a paste, or takes the clipboard from the app.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Abandon(FakeWaylandCompositor compositor, Step step)
    {
        if (step.Detail % (1 + 1) == 0)
        {
            compositor.HangUpOnSource(MimeTypes[step.Detail % MimeTypes.Length]);
            return;
        }

        compositor.CancelSource();
    }

    /// <summary>Drops a drag or takes it away.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void End(FakeWaylandCompositor compositor, Step step)
    {
        if (step.Detail % (1 + 1 + 1) == 0)
        {
            compositor.LeaveDrag();
            return;
        }

        compositor.DropDrag();
    }

    /// <summary>Sends an event that names an offer or a source out of turn.</summary>
    /// <param name="compositor">The compositor.</param>
    /// <param name="step">The step.</param>
    private static void Stray(FakeWaylandCompositor compositor, Step step)
    {
        var device = compositor.IdOf("wl_data_device");
        switch (step.Detail % (1 + 1 + 1 + 1 + 1))
        {
            case 1 + 1 + 1 + 1:
            {
                compositor.SendTo(device, DeviceMotion, 0, 0, 0);
                break;
            }

            case 0:
            {
                compositor.SendTo(device, DeviceSelection, compositor.LastOffer);
                break;
            }

            case 1:
            {
                compositor.SendTo(device, DeviceEnter, 0, 0, 0, 0, step.Detail % (1 + 1) == 0 ? 0 : compositor.LastOffer);
                break;
            }

            case 1 + 1:
            {
                compositor.SendEvent("wl_data_source", SourceSend);
                break;
            }

            default:
            {
                compositor.SendEvent("wl_data_source", step.Detail % (1 + 1 + 1));
                break;
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Act">What happens.</param>
    /// <param name="Detail">Chooses the variation.</param>
    /// <param name="Text">The text.</param>
    private sealed record Step(Act Act, int Detail, string Text);
}
