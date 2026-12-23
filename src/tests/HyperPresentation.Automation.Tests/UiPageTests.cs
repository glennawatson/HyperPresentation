// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a page opens a window with no display on a thread of its own, runs steps on it and closes it.</summary>
public sealed class UiPageTests
{
    /// <summary>The failure a step of a closed page gives.</summary>
    private const string Closed = "The page is closed.";

    /// <summary>The identifier of the form's counting button.</summary>
    private const string Save = "save";

    /// <summary>An identifier no element has.</summary>
    private const string Missing = "missing";

    /// <summary>Verifies that a page opens its window at the size asked for, shown, active and drawn.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchAsync_OpensTheWindowAsAsked(CancellationToken cancellationToken)
    {
        const int width = 320;
        const int height = 240;
        const double scale = 2;
        var traits = new PlatformTraits(InputConventions.Windows, RenderBackendKind.Cpu);
        var options = new UiPageOptions { Width = width, Height = height, Scale = scale, Traits = traits, Window = new("Reader", 0, 0) };

        await using var page = await UiPage.LaunchAsync(static () => new Column(), options, cancellationToken);
        var platform = page.Headless!;

        await Assert.That(page.Options).IsSameReferenceAs(options);
        await Assert.That(page.Platform.Inner).IsSameReferenceAs(platform);
        await Assert.That(platform.ClientSize.Width).IsEqualTo(width);
        await Assert.That(platform.ClientSize.Height).IsEqualTo(height);
        await Assert.That(platform.Scale).IsEqualTo(scale);
        await Assert.That(platform.Traits).IsSameReferenceAs(traits);
        await Assert.That(platform.Title).IsEqualTo("Reader");
        await Assert.That(platform.IsShown && platform.IsActive).IsTrue();
        await Assert.That(platform.FramesDrawn).IsGreaterThanOrEqualTo(1);
        await Assert.That(page.Closed.IsCompleted).IsFalse();
        await Assert.That(await page.InvokeAsync(ui => ReferenceEquals(ui, page.Window) && page.IsAtRest, cancellationToken)).IsTrue();
    }

    /// <summary>
    /// Verifies that a page runs controls attached to its window given as a platform's opened window, which is how the app class a
    /// build writes takes it, and that the window attached that way closes with the page.
    /// </summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchAsync_WithItsWindowGivenAsAnOpenedWindow_RunsTheControlsAndCloses(CancellationToken cancellationToken)
    {
        var clicks = 0;
        var page = await UiPage.LaunchAsync(
            window =>
            {
                var go = new Button { Text = "Go" };
                _ = go.Clicked.SubscribeSafe(_ => clicks++);
                var column = new Column();
                column.Add(go);
                var opened = window.ToAccessibleWindow();
                return UiWindow.Attach(opened.Window, column, new("Whole app", 0, 0), opened);
            },
            new(),
            cancellationToken);

        await page.GetByRole(AccessibleRole.Button, "Go").ClickAsync(cancellationToken);
        await page.DisposeAsync();

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(page.Closed.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Verifies that a page opens on a window the caller attaches, and runs the app's awaits on the window's thread.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchAsync_WithAWindowTheCallerAttaches_RunsItOnItsOwnThread(CancellationToken cancellationToken)
    {
        await using var page = await UiPage.LaunchAsync(
            static window => UiWindow.Attach(window, new Column(), new("Attached", 0, 0)),
            new(),
            cancellationToken);

        var thread = await page.InvokeAsync(static _ => Environment.CurrentManagedThreadId, cancellationToken);
        var context = await page.InvokeAsync(static ui => ReferenceEquals(SynchronizationContext.Current, ui.Context), cancellationToken);

        await Assert.That(thread).IsEqualTo(page.Window.Context.Thread);
        await Assert.That(thread).IsNotEqualTo(Environment.CurrentManagedThreadId);
        await Assert.That(context).IsTrue();
        await Assert.That(page.Platform.Traits).IsSameReferenceAs(HeadlessWindow.DefaultTraits);
    }

    /// <summary>Verifies that a page that cannot open says why and leaves nothing running.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchAsync_ThatCannotOpen_SaysWhy(CancellationToken cancellationToken)
    {
        using var cancelled = new CancellationTokenSource();
        var options = new UiPageOptions();

        var thrown = await Assert.That(() => UiPage.LaunchAsync(static () => throw new FormatException("No form."), cancellationToken)).Throws<FormatException>();
        var elsewhere = await Assert.That(() => UiPage.LaunchAsync(OpenElsewhere, options, cancellationToken)).Throws<InvalidOperationException>();
        var closed = await Assert.That(() => UiPage.LaunchAsync(OpenAndClose, options, cancellationToken)).Throws<InvalidOperationException>();
        await Assert.That(static () => UiPage.LaunchAsync(static () => new Column(), new(true))).Throws<OperationCanceledException>();
        await Assert.That(
            () => UiPage.LaunchAsync(
                () =>
                {
                    cancelled.Cancel();
                    return new Column();
                },
                cancelled.Token)).Throws<OperationCanceledException>();

        await Assert.That(thrown!.Message).IsEqualTo("No form.");
        await Assert.That(elsewhere!.Message).Contains("must be attached to the window the page gives");
        await Assert.That(closed!.Message).IsEqualTo(Closed);
        await Assert.That(() => UiPage.LaunchAsync((Func<IElement>)null!, options, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchAsync(static () => new Column(), null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchAsync((Func<DrivenWindow, UiWindow>)null!, options, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => UiPage.LaunchAsync(OpenAndClose, null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that keys and text go to whatever has the keyboard.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PressAsyncAndTypeAsync_GoToWhatHasTheKeyboard(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.GetById("name").FocusAsync(cancellationToken);
        await page.TypeAsync("Ada", cancellationToken);
        await page.PressAsync(Key.Back, cancellationToken);
        await page.PressAsync(Key.Tab, KeyModifiers.None, cancellationToken);

        await Assert.That(await page.InvokeAsync(_ => form.Name.Text, cancellationToken)).IsEqualTo("Ad");
        await Assert.That(await page.InvokeAsync(ui => ReferenceEquals(ui.Host.Focused, form.Wrap), cancellationToken)).IsTrue();
        await Assert.That(() => page.TypeAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the pointer can be moved, pressed and let go a step at a time, as a drag is.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerSteps_PressWhereThePointerIs(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        var bounds = (await page.GetById(Save).NodeAsync(cancellationToken)).Bounds;

        await page.MovePointerAsync(bounds.X + 1, bounds.Y + 1, PointerButtons.None, cancellationToken);
        await page.PointerDownAsync(PointerButtons.Left, cancellationToken);
        await page.PointerUpAsync(PointerButtons.Left, cancellationToken);

        await Assert.That(form.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that resizing lays the window out at its new size.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResizeAsync_LaysTheWindowOutAgain(CancellationToken cancellationToken)
    {
        const int side = 300;
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.ResizeAsync(side, side, cancellationToken);

        await Assert.That(await page.InvokeAsync(_ => form.Root.Bounds.Width, cancellationToken)).IsEqualTo(side);
        await Assert.That(() => page.ResizeAsync(0, side, cancellationToken)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => page.ResizeAsync(side, 0, cancellationToken)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that work run on the window's thread changes the window before the step ends, and that its failure reaches the test.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvokeAsync_RunsWorkOnTheWindowThread(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.InvokeAsync(_ => form.Save.Text = "Store", cancellationToken);
        await page.WaitForRestAsync(cancellationToken);
        var failure = await Assert.That(() => page.InvokeAsync(static _ => throw new FormatException("Bad work."), cancellationToken)).Throws<FormatException>();

        await Assert.That(await page.GetById(Save).TextAsync(cancellationToken)).IsEqualTo("Store");
        await Assert.That(failure!.Message).IsEqualTo("Bad work.");
        await Assert.That(() => page.InvokeAsync(null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => page.InvokeAsync((Func<UiWindow, int>)null!, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the outline lists the elements with their roles, names, words and identifiers.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescribeAsync_OutlinesTheWindow(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        await page.GetById("name").FillAsync("Ada", cancellationToken);

        var outline = await page.DescribeAsync(cancellationToken);

        await Assert.That(outline).StartsWith("- Application \"Automation\"\n  - Window \"Automation\"");
        await Assert.That(outline).Contains("      - Edit \"Name\" [focused]: \"Ada\" #name\n");
        await Assert.That(outline).Contains("      - Button \"Delete\" [disabled]\n");
    }

    /// <summary>Verifies that a picture of the window is the frame it drew, as RGBA a PNG can be made of.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenshotAsync_CopiesTheFrame(CancellationToken cancellationToken)
    {
        const int side = 64;
        const uint opaque = 0xFF000000;
        var options = new UiPageOptions { Width = side, Height = side };
        await using var page = await UiPage.LaunchAsync(static () => new Column(), options, cancellationToken);

        var picture = await page.ScreenshotAsync(cancellationToken);
        var background = options.Window.Palette.Window.Background;
        var first = picture.Rgba.ToArray();

        await Assert.That(picture.Width).IsEqualTo(side);
        await Assert.That(picture.Height).IsEqualTo(side);
        await Assert.That(picture.IsComplete).IsTrue();
        await Assert.That(opaque | ((uint)first[0] << 16) | ((uint)first[1] << 8) | first[2]).IsEqualTo(background);
        await Assert.That(ClipboardPictures.ToPng(picture, cancellationToken).Length).IsGreaterThan(0);
    }

    /// <summary>Verifies that a step ends as cancelled when its token is cancelled before or while it waits.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Steps_WhenCancelled_EndAsCancelled(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = page.GetById(Missing).NodeAsync(stop.Token);
        await page.WaitForRestAsync(cancellationToken);
        await stop.CancelAsync();

        await Assert.That(() => waiting).Throws<OperationCanceledException>();
        await Assert.That(() => page.WaitForRestAsync(stop.Token)).Throws<OperationCanceledException>();
        await Assert.That(await page.GetById(Save).CountAsync(cancellationToken)).IsEqualTo(1);
    }

    /// <summary>Verifies that disposing a page fails the steps still waiting and those asked for afterwards.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposeAsync_FailsWaitingAndLaterSteps(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        var waiting = page.GetById(Missing).NodeAsync(cancellationToken);
        await page.WaitForRestAsync(cancellationToken);

        await page.DisposeAsync();
        await page.DisposeAsync();

        var waited = await Assert.That(() => waiting).Throws<InvalidOperationException>();
        var later = await Assert.That(() => page.WaitForRestAsync(cancellationToken)).Throws<InvalidOperationException>();
        await Assert.That(waited!.Message).IsEqualTo(Closed);
        await Assert.That(later!.Message).IsEqualTo(Closed);
        await Assert.That(page.Closed.IsCompletedSuccessfully).IsTrue();
        await Assert.That(page.Headless!.Tree).IsNotNull();
    }

    /// <summary>Verifies that a page ends when the app closes its window.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Closed_EndsWhenTheAppClosesTheWindow(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;

        await page.InvokeAsync(static ui => ui.Close(), cancellationToken);
        await page.Closed.WaitAsync(cancellationToken);

        await Assert.That(() => page.WaitForRestAsync(cancellationToken)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that work the app posted that fails ends the page, and that later steps say why.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PostedWork_ThatFails_EndsThePageWithTheReason(CancellationToken cancellationToken)
    {
        var (running, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        var (closing, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var first = running;
        await using var second = closing;

        var whileRunning = await Assert.That(() => running.InvokeAsync(static ui => ui.Context.Post(static _ => throw new FormatException("Bad post."), null), cancellationToken))
            .Throws<InvalidOperationException>();
        var whileClosing = await Assert.That(
            () => closing.InvokeAsync(
                static ui =>
                {
                    ui.Context.Post(static _ => throw new FormatException("Late post."), null);
                    ui.Close();
                },
                cancellationToken)).Throws<InvalidOperationException>();
        await running.Closed.WaitAsync(cancellationToken);
        var later = await Assert.That(() => running.WaitForRestAsync(cancellationToken)).Throws<InvalidOperationException>();

        await Assert.That(whileRunning!.InnerException!.Message).IsEqualTo("Bad post.");
        await Assert.That(whileClosing!.InnerException!.Message).IsEqualTo("Late post.");
        await Assert.That(later!.InnerException).IsTypeOf<FormatException>();
    }

    /// <summary>Verifies that a step fails when the window no longer publishes its elements.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Steps_WhenTheTreeIsNotPublished_Fail(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        await page.InvokeAsync(static ui => ui.Host.Reader = null, cancellationToken);

        var failure = await Assert.That(() => page.GetById(Save).CountAsync(cancellationToken)).Throws<InvalidOperationException>();

        await Assert.That(failure!.Message).Contains("no longer publishes its elements");
    }

    /// <summary>Verifies that a step that gave its input fails when the window never comes to rest after it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Steps_WhenTheWindowNeverRests_TimeOut(CancellationToken cancellationToken)
    {
        var (page, form) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        await page.InvokeAsync(ui => form.Save.Clicked.SubscribeSafe(_ => PostForever(ui.Context)), cancellationToken);

        var failure = await Assert.That(() => page.GetById(Save).WithTimeout(SampleForm.Short).ClickAsync(cancellationToken)).Throws<TimeoutException>();

        await Assert.That(failure!.Message).Contains("the window has not come to rest; work posted to the window's thread is waiting.");
        await Assert.That(form.Saves).IsEqualTo(1);
    }

    /// <summary>Verifies that what keeps a window from rest is named: posted work first, then layout, then a frame not drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrestOf_NamesWhatTheWindowWaitsFor()
    {
        await Assert.That(UiPage.UnrestOf(1, true, true)).IsEqualTo("work posted to the window's thread is waiting");
        await Assert.That(UiPage.UnrestOf(0, true, true)).IsEqualTo("the controls are waiting to be laid out");
        await Assert.That(UiPage.UnrestOf(0, false, true)).IsEqualTo("the system has not drawn the frame the window asked for");
        await Assert.That(UiPage.UnrestOf(0, false, false)).IsNull();
    }

    /// <summary>Verifies that the message of a step that ran out of time says what it waited for, and what keeps the window from rest when something does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeoutMessage_SaysWhatWasWaitedFor()
    {
        var atRest = UiPage.TimeoutMessage(SampleForm.Short, "click it", "it is disabled", null);
        var moving = UiPage.TimeoutMessage(SampleForm.Short, "click it", "it is disabled", "the controls are waiting to be laid out");

        await Assert.That(atRest).IsEqualTo("Timed out after 400 ms waiting to click it: it is disabled.");
        await Assert.That(moving).IsEqualTo("Timed out after 400 ms waiting to click it: it is disabled; the controls are waiting to be laid out.");
    }

    /// <summary>Verifies that a step cancelled while it waits ends as cancelled, and the page goes on to take the steps after it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Steps_CancelledWhileTheyWait_EndAndLeaveThePageRunning(CancellationToken cancellationToken)
    {
        var (page, _) = await SampleForm.OpenAsync(new(), cancellationToken);
        await using var closing = page;
        using var cancelled = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var waiting = page.GetByText("Never shown").WaitForCountAsync(1, cancelled.Token);
        await page.WaitForRestAsync(cancellationToken);
        await cancelled.CancelAsync();
        await page.WaitForRestAsync(cancellationToken);

        await Assert.That(() => waiting).Throws<OperationCanceledException>();
        await Assert.That(await page.GetById(Save).CountAsync(cancellationToken)).IsEqualTo(1);
    }

    /// <summary>Verifies that a window that keeps moving is drawn at the pace of a display and still takes steps.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Steps_WhileSomethingKeepsMoving_StillGoAhead(CancellationToken cancellationToken)
    {
        var clicks = 0;
        var options = new UiPageOptions { Window = new("Busy", 0, 0) { ReduceMotion = false } };
        await using var page = await UiPage.LaunchAsync(
            () =>
            {
                var column = new Column();
                var go = new Button { Text = "Go" };
                _ = go.Clicked.SubscribeSafe(_ => clicks++);
                column.Add(new BusyIndicator { IsActive = true });
                column.Add(go);
                return column;
            },
            options,
            cancellationToken);

        await page.GetByRole(AccessibleRole.Button, "Go").ClickAsync(cancellationToken);
        await page.GetByRole(AccessibleRole.Button, "Go").ClickAsync(cancellationToken);
        var (animating, delay) = await page.InvokeAsync(ui => (ui.Host.IsAnimating, page.Headless!.FrameDelay), cancellationToken);

        await Assert.That(clicks).IsEqualTo(1 + 1);
        await Assert.That(animating).IsTrue();
        await Assert.That(delay).IsEqualTo(options.FrameDelay);
    }

    /// <summary>Attaches controls to a window other than the one the page gave.</summary>
    /// <param name="given">The window the page gave.</param>
    /// <returns>The window of controls, in a window of its own.</returns>
    private static UiWindow OpenElsewhere(DrivenWindow given)
    {
        var other = new HeadlessWindow(given.ClientSize.Width, given.ClientSize.Height);
        return UiWindow.Attach(other, new Column(), new("Elsewhere", 0, 0), other);
    }

    /// <summary>Attaches controls to the page's window and closes it at once, as an app that quits while it starts.</summary>
    /// <param name="given">The window the page gave.</param>
    /// <returns>The closed window of controls.</returns>
    private static UiWindow OpenAndClose(DrivenWindow given)
    {
        var window = UiWindow.Attach(given, new Column(), new("Closing", 0, 0));
        window.Close();
        return window;
    }

    /// <summary>Posts work that posts itself again, so the window's thread always has work waiting.</summary>
    /// <param name="context">The context of the window's thread.</param>
    private static void PostForever(SynchronizationContext context) => context.Post(static state => PostForever((SynchronizationContext)state!), context);
}
