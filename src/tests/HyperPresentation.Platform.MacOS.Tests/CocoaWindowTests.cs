// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// Opens a real Cocoa window. AppKit only works on a process's main thread, which a test does not have, so the test starts the
/// window run app and reads what it reports.
/// </summary>
public sealed class CocoaWindowTests
{
    /// <summary>The longest the window run may take, in seconds.</summary>
    private const double TimeoutSeconds = 120;

    /// <summary>The highest event type generated, past every pointer type AppKit defines.</summary>
    private const int LastEventType = 30;

    /// <summary>The highest button number generated, past the back and forward buttons.</summary>
    private const int LastButton = 5;

    /// <summary>AppKit's <c>NSEventTypeOtherMouseDown</c>.</summary>
    private const int OtherMouseDown = 25;

    /// <summary>AppKit's <c>NSEventTypeOtherMouseUp</c>.</summary>
    private const int OtherMouseUp = 26;

    /// <summary>The button number AppKit gives the middle button.</summary>
    private const int MiddleButtonNumber = 2;

    /// <summary>
    /// The button of each press and release that needs no button number, from AppKit's documented <c>NSEventType</c> values:
    /// LeftMouseDown 1, LeftMouseUp 2, RightMouseDown 3 and RightMouseUp 4.
    /// </summary>
    private static readonly Dictionary<int, PointerButtons> DocumentedButtons = new() { [1] = PointerButtons.Left, [2] = PointerButtons.Left, [3] = PointerButtons.Right, [4] = PointerButtons.Right };

    /// <summary>The presses, from the same values: LeftMouseDown, RightMouseDown and OtherMouseDown.</summary>
    private static readonly int[] DocumentedPresses = [1, 3, OtherMouseDown];

    /// <summary>The moves, from the same values: MouseMoved 5, LeftMouseDragged 6, RightMouseDragged 7 and OtherMouseDragged 27.</summary>
    private static readonly int[] DocumentedMoves = [5, 6, 7, 27];

    /// <summary>A Cocoa window opens and copies to the pasteboard.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowOpensAndCopiesToThePasteboard(CancellationToken cancellationToken)
    {
        var report = await RunAsync(string.Empty, cancellationToken);

        await Assert.That(report).Contains("clipboard: ok");
        await Assert.That(report).Contains("result: ok");
    }

    /// <summary>Every step of the window run worked: the window, input, menus, accessibility, drawing and closing.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task EveryWindowStepWorks(CancellationToken cancellationToken)
    {
        var report = await RunAsync(string.Empty, cancellationToken);

        await Assert.That(report).DoesNotContain(": failed");
        await Assert.That(report).Contains("pointer: ok");
        await Assert.That(report).Contains("keyboard: ok");
        await Assert.That(report).Contains("menu entries: ok");
        await Assert.That(report).Contains("accessibility publish: ok");
        await Assert.That(report).Contains("frames: ok");
        await Assert.That(report).Contains("user close: ok");
        await Assert.That(report).Contains("after dispose: ok");
    }

    /// <summary>Alerts and file panels show, and are ended by the run program as a click would end them.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task.</returns>
    [Test]
    public async Task DialogsShowAndEnd(CancellationToken cancellationToken)
    {
        var report = await RunAsync("dialogs", cancellationToken);

        await Assert.That(report).Contains("alerts: ok");
        await Assert.That(report).Contains("open panels: ok");
        await Assert.That(report).Contains("save panels: ok");
        await Assert.That(report).Contains("result: ok");
    }

    /// <summary>
    /// Verifies every event type and button number against the types AppKit documents: the left and right buttons by their own
    /// types, the middle button among the other-button types, the four move and drag types, and nothing else. The button number is
    /// read only for an other-button press or release.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PointerEvents_MatchTheDocumentedEventTypes()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, LastEventType], Gen.Int[0, LastButton]).Sample(
            (type, button) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var reads = 0;
                var found = CocoaWindow.ButtonOf(
                    (CocoaEventType)type,
                    0,
                    _ =>
                    {
                        reads++;
                        return button;
                    });
                var otherButton = type is OtherMouseDown or OtherMouseUp;
                return found == Expected(type, button)
                    && reads == (otherButton ? 1 : 0)
                    && CocoaWindow.IsPress((CocoaEventType)type) == DocumentedPresses.Contains(type)
                    && CocoaWindow.IsMove((CocoaEventType)type) == DocumentedMoves.Contains(type);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>A frame is shown only by an open window with a layer, and only when it has pixels.</summary>
    /// <param name="disposed">Not 0 once the window is disposed.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="hasLayer">Whether the window has a layer.</param>
    /// <param name="expected">Whether the frame is shown.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0, 8, true, true)]
    [Arguments(1, 8, true, false)]
    [Arguments(0, 0, true, false)]
    [Arguments(0, 8, false, false)]
    public async Task FramesShowOnlyWhenTheWindowCanShowThem(int disposed, int width, bool hasLayer, bool expected)
    {
        using var layer = hasLayer ? new CALayer() : null;

        var shown = layer is null ? ObjectiveCObject.None : layer.Object;

        await Assert.That(CocoaWindow.CanPresent(disposed, new(width, width), shown)).IsEqualTo(expected);
    }

    /// <summary>Starts the window run program and waits for it to end.</summary>
    /// <param name="argument">The program's argument, or empty for none.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>What the program wrote, ending with its verdict when it ran to the end.</returns>
    /// <exception cref="InvalidOperationException">The program could not be started.</exception>
    private static async Task<string> RunAsync(string argument, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(CocoaWindowRunPath.Program) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (argument.Length > 0)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The window run program did not start.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            // A window run that hangs is ended, which closes its output, so the test can report what it wrote up to then.
            process.Kill(true);
        }

        return $"{await output}{await errors}";
    }

    /// <summary>Gets the button an event type and button number should report.</summary>
    /// <param name="type">The event type.</param>
    /// <param name="button">The button number, counted from 0 for the left.</param>
    /// <returns>The button.</returns>
    private static PointerButtons Expected(int type, int button) => button == MiddleButtonNumber && type is OtherMouseDown or OtherMouseUp
        ? PointerButtons.Middle
        : DocumentedButtons.GetValueOrDefault(type);
}
