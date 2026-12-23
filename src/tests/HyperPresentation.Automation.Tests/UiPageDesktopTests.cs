// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>
/// Checks that a page drives a window a platform opened as it drives a headless one. A headless window stands for the platform's
/// here, so the checks need no desktop; the page is told nothing of what kind of window it was given.
/// </summary>
public sealed class UiPageDesktopTests
{
    /// <summary>The width of the window the platform opens.</summary>
    private const int Width = 300;

    /// <summary>The height of the window the platform opens.</summary>
    private const int Height = 200;

    /// <summary>The words on the button the tests click.</summary>
    private const string Go = "Go";

    /// <summary>Why a platform with no display opens no window.</summary>
    private const string NoDisplay = "No display.";

    /// <summary>Verifies that a page opened on a platform's window clicks, reads, resizes through the desktop and takes a picture.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchOnDesktopAsync_DrivesTheWindowThePlatformOpened(CancellationToken cancellationToken)
    {
        const double scale = 2;
        var clicks = 0;
        HeadlessWindow? opened = null;
        await using var page = await UiPage.LaunchOnDesktopAsync(
            () =>
            {
                opened = new(Width, Height, scale);
                return new(opened, opened);
            },
            () => Content(() => clicks++),
            new(),
            cancellationToken);

        await page.GetByRole(AccessibleRole.Button, Go).ClickAsync(cancellationToken);
        await page.ResizeAsync(Width + Width, Height + Height, cancellationToken);
        var picture = await page.ScreenshotAsync(cancellationToken);

        await Assert.That(page.Headless).IsNull();
        await Assert.That(page.Platform.Inner).IsSameReferenceAs(opened);
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(opened!.ClientSize.Width).IsEqualTo(Width + Width);
        await Assert.That(opened.ClientSize.Height).IsEqualTo(Height + Height);
        await Assert.That(picture.Width).IsEqualTo(Width + Width);
        await Assert.That(opened.FrameDelay).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>
    /// Verifies that a click lands on a control of a window that sits away from the screen's corner. The tree says where a control
    /// is on the screen, and the pointer's place is counted from the window's corner.
    /// </summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickAsync_OnAWindowAwayFromTheScreensCorner_LandsOnTheControl(CancellationToken cancellationToken)
    {
        var clicks = 0;
        await using var page = await UiPage.LaunchOnDesktopAsync(
            static () =>
            {
                var opened = new HeadlessWindow(Width, Height, 1) { ScreenOrigin = new(Width + Width, Height + Height) };
                return new(opened, opened);
            },
            () => Content(() => clicks++),
            new(),
            cancellationToken);
        var go = page.GetByRole(AccessibleRole.Button, Go);

        await go.ClickAsync(cancellationToken);
        var node = await go.NodeAsync(cancellationToken);

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(node.Bounds.X).IsGreaterThanOrEqualTo(Width + Width);
        await Assert.That(node.Bounds.Y).IsGreaterThanOrEqualTo(Height + Height);
    }

    /// <summary>Verifies that a page on a window the caller attaches runs on a thread of its own, and that a window that cannot open says why.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchOnDesktopAsync_WithAWindowTheCallerAttaches_OpensOrSaysWhyNot(CancellationToken cancellationToken)
    {
        var options = new UiPageOptions();
        await using var page = await UiPage.LaunchOnDesktopAsync(Open, Attach, options, cancellationToken);

        var thread = await page.InvokeAsync(static _ => Environment.CurrentManagedThreadId, cancellationToken);
        var noDisplay = await Assert.That(() => UiPage.LaunchOnDesktopAsync(static () => throw new PlatformNotSupportedException(NoDisplay), Attach, options, cancellationToken))
            .Throws<PlatformNotSupportedException>();

        await Assert.That(thread).IsNotEqualTo(Environment.CurrentManagedThreadId);
        await Assert.That(noDisplay!.Message).IsEqualTo(NoDisplay);
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(null!, Attach, options, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(Open, (Func<DrivenWindow, UiWindow>)null!, options, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(Open, Attach, null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(Open, (Func<IElement>)null!, options, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(Open, static () => new Column(), null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchOnDesktopAsync(Open, Attach, options, new(true))).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that a window can be opened and pumped on the calling thread while another thread drives it, and that the page closes when the driving ends.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DriveOnThisThread_PumpsHereUntilTheDrivingEnds(CancellationToken cancellationToken)
    {
        var clicks = 0;
        var windowThread = 0;
        UiPage? driven = null;
        var before = SynchronizationContext.Current;

        var done = UiPage.DriveOnThisThread(
            Open,
            window => UiWindow.Attach(window, Content(() => clicks++), new("Here", 0, 0)),
            new(),
            async (page, stop) =>
            {
                driven = page;
                await page.GetByRole(AccessibleRole.Button, Go).ClickAsync(stop);
                windowThread = await page.InvokeAsync(static _ => Environment.CurrentManagedThreadId, stop);
            },
            cancellationToken);
        var here = Environment.CurrentManagedThreadId;
        var after = SynchronizationContext.Current;
        await done;

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(windowThread).IsEqualTo(here);
        await Assert.That(after).IsSameReferenceAs(before);
        await Assert.That(driven!.Closed.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Verifies that driving that fails, a window that cannot open and a cancelled start each end the task that way.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DriveOnThisThread_ThatFails_EndsTheTaskThatWay(CancellationToken cancellationToken)
    {
        var options = new UiPageOptions();
        Func<UiPage, CancellationToken, Task> nothing = static (_, _) => Task.CompletedTask;

        var failed = UiPage.DriveOnThisThread(Open, Attach, options, static (_, _) => throw new FormatException("Bad step."), cancellationToken);
        var unopened = UiPage.DriveOnThisThread(static () => throw new PlatformNotSupportedException(NoDisplay), Attach, options, nothing, cancellationToken);
        var cancelled = UiPage.DriveOnThisThread(Open, Attach, options, nothing, new(true));

        await Assert.That(() => failed).Throws<FormatException>();
        await Assert.That(() => unopened).Throws<PlatformNotSupportedException>();
        await Assert.That(() => cancelled).Throws<OperationCanceledException>();
        await Assert.That(() => UiPage.DriveOnThisThread(null!, Attach, options, nothing, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.DriveOnThisThread(Open, null!, options, nothing, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.DriveOnThisThread(Open, Attach, null!, nothing, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.DriveOnThisThread(Open, Attach, options, null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a picture is taken only of a window that draws on the CPU.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_NeedsAWindowDrawnOnTheCpu()
    {
        using var onCpu = new FakeWindow(Width, Height);
        using var onGpu = new FakeWindow(Width, Height) { ReportedKind = RenderBackendKind.Vulkan };

        var picture = UiPictures.Capture(onCpu.Backend);
        var refused = await Assert.That(() => UiPictures.Capture(onGpu.Backend)).Throws<NotSupportedException>();

        await Assert.That(picture.Width).IsEqualTo(Width);
        await Assert.That(picture.Height).IsEqualTo(Height);
        await Assert.That(refused!.Message).Contains("draws on Vulkan");
        await Assert.That(static () => UiPictures.Capture(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the logical length asked of a real window for a length in device pixels.</summary>
    /// <param name="pixels">The length in device pixels.</param>
    /// <param name="scale">The device pixels per logical pixel.</param>
    /// <param name="expected">The logical length.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Width, 1.0, Width)]
    [Arguments(Width, 2.0, Width / 2)]
    [Arguments(1, 2.0, 1)]
    [Arguments(Height, 1.5, 133)]
    public async Task LogicalLength_DividesByTheScale(int pixels, double scale, int expected) =>
        await Assert.That(UiPage.LogicalLength(pixels, scale)).IsEqualTo(expected);

    /// <summary>Fuzzes lengths and scales: the logical length is at least 1 and within a pixel of the length it stands for.</summary>
    [Test]
    [Category("Fuzz")]
    public void LogicalLength_AnyLengthAndScale_StaysWithinAPixel() =>
        Gen.Select(Gen.Int[1, short.MaxValue], Gen.Double[0.5, 4]).Sample(
            static (pixels, scale) =>
            {
                var logical = UiPage.LogicalLength(pixels, scale);
                return logical >= 1 && (logical == 1 || Math.Abs((logical * scale) - pixels) <= scale);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Opens a window as a platform does: a window and its bridge to screen readers.</summary>
    /// <returns>The window.</returns>
    private static AccessibleWindow Open()
    {
        var window = new HeadlessWindow(Width, Height);
        return new(window, window);
    }

    /// <summary>Attaches a column of controls to the page's window.</summary>
    /// <param name="window">The window the page gave.</param>
    /// <returns>The running window.</returns>
    private static UiWindow Attach(DrivenWindow window) => UiWindow.Attach(window, new Column(), new("Attached", 0, 0));

    /// <summary>Makes a column with one button.</summary>
    /// <param name="clicked">Called when the button is clicked.</param>
    /// <returns>The column.</returns>
    private static Column Content(Action clicked)
    {
        var column = new Column();
        var go = new Button { Text = Go };
        _ = go.Clicked.SubscribeSafe(_ => clicked());
        column.Add(go);
        return column;
    }
}
