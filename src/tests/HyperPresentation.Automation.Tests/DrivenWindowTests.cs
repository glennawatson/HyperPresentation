// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a driven window passes everything to and from the window behind it, and adds the input it is sent.</summary>
public sealed class DrivenWindowTests
{
    /// <summary>The width of the window behind.</summary>
    private const int Width = 40;

    /// <summary>The height of the window behind.</summary>
    private const int Height = 30;

    /// <summary>The most steps a fuzzed run takes.</summary>
    private const int MostSteps = 20;

    /// <summary>Verifies that the window reports what the window behind it reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AreThoseOfTheWindowBehind()
    {
        const double scale = 1.5;
        const long handle = 77;
        var inner = new FakeWindow(Width, Height)
        {
            Scale = scale,
            NativeHandle = handle,
            ScreenOrigin = new(1, 1 + 1),
            IsActive = true,
            IsMaximized = true,
            IsFullScreen = true,
            IsAssistiveTechnologyActive = false,
        };
        IPlatformWindow behind = inner;
        using var window = new DrivenWindow(inner);

        await Assert.That(window.Inner).IsSameReferenceAs(inner);
        await Assert.That(window.ClientSize).IsEqualTo(inner.ClientSize);
        await Assert.That(window.ScreenOrigin).IsEqualTo(inner.ScreenOrigin);
        await Assert.That(window.NativeHandle).IsEqualTo(handle);
        await Assert.That(window.Scale).IsEqualTo(scale);
        await Assert.That(window.Traits).IsSameReferenceAs(inner.Traits);
        await Assert.That(window.Backend).IsSameReferenceAs(inner.Backend);
        await Assert.That(window.SystemMonitor).IsNull();
        await Assert.That(window.Turns).IsNull();
        await Assert.That(window.IsActive && window.IsMaximized && window.IsFullScreen && window.HasSystemFrame).IsTrue();
        await Assert.That(window.Accessibility).IsSameReferenceAs(window);
        await Assert.That(window.IsAssistiveTechnologyActive).IsTrue();
        await Assert.That(window.IsFramePending).IsFalse();
        await Assert.That(window.Resized).IsSameReferenceAs(behind.Resized);
        await Assert.That(window.StateChanged).IsSameReferenceAs(behind.StateChanged);
        await Assert.That(window.Reconnected).IsSameReferenceAs(behind.Reconnected);
        await Assert.That(window.DisplaysChanged).IsSameReferenceAs(behind.DisplaysChanged);
        await Assert.That(window.SurroundingDeleted).IsSameReferenceAs(behind.SurroundingDeleted);
        await Assert.That(window.SurroundingSelected).IsSameReferenceAs(behind.SurroundingSelected);
        await Assert.That(window.FileDrops).IsSameReferenceAs(behind.FileDrops);
        await Assert.That(window.Drops).IsSameReferenceAs(behind.Drops);
        await Assert.That(window.Compositions).IsSameReferenceAs(behind.Compositions);
    }

    /// <summary>Verifies that input the window is sent and input the window behind it reads are published alike.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Input_SentAndRead_IsPublished()
    {
        var inner = new FakeWindow(Width, Height);
        using var window = new DrivenWindow(inner);
        var seen = new List<string>();
        var key = new KeyInput(Key.Enter, KeyModifiers.Shift);
        var pointer = new PointerInput(1, 1 + 1, PointerButtons.Left, KeyModifiers.None);
        var typed = new TypedCharacter(new Rune('a'), KeyModifiers.None);
        var scroll = new ScrollInput(0, 1, KeyModifiers.None);
        using var keyDown = window.KeyDown.SubscribeSafe(value => seen.Add($"down {value.Key}"));
        using var keyUp = window.KeyUp.SubscribeSafe(value => seen.Add($"up {value.Key}"));
        using var text = window.TextInput.SubscribeSafe(value => seen.Add($"text {value.Character}"));
        using var pointerDown = window.PointerDown.SubscribeSafe(value => seen.Add($"press {value.X}"));
        using var pointerUp = window.PointerUp.SubscribeSafe(value => seen.Add($"release {value.Y}"));
        using var moved = window.PointerMoved.SubscribeSafe(value => seen.Add($"move {value.Buttons}"));
        using var cancelled = window.PointerCancelled.SubscribeSafe(_ => seen.Add("cancel"));
        using var left = window.PointerLeft.SubscribeSafe(_ => seen.Add("leave"));
        using var scrolled = window.Scrolled.SubscribeSafe(value => seen.Add($"scroll {value.Up}"));
        using var close = window.CloseRequested.SubscribeSafe(_ => seen.Add("close"));
        string[] once = ["down Enter", "up Enter", "text a", "press 1", "release 2", "move Left", "cancel", "leave", "scroll 1", "close"];

        window.SendKeyDown(key);
        window.SendKeyUp(key);
        window.SendText(typed);
        window.SendPointerDown(pointer);
        window.SendPointerUp(pointer);
        window.SendPointerMove(pointer);
        window.SendPointerCancel(pointer);
        window.SendPointerLeave();
        window.SendScroll(scroll);
        window.Close();
        inner.KeyDown.OnNext(key);
        inner.KeyUp.OnNext(key);
        inner.TextInput.OnNext(typed);
        inner.PointerDown.OnNext(pointer);
        inner.PointerUp.OnNext(pointer);
        inner.PointerMoved.OnNext(pointer);
        inner.PointerCancelled.OnNext(pointer);
        inner.PointerLeft.OnNext(default);
        inner.Scrolled.OnNext(scroll);
        inner.CloseRequested.OnNext(default);

        await Assert.That(seen).IsEquivalentTo([.. once, .. once]);
    }

    /// <summary>Verifies that a frame is waited for from when it is asked for until the window behind draws it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestFrame_IsPendingUntilTheWindowBehindDraws()
    {
        var inner = new FakeWindow(Width, Height);
        using var window = new DrivenWindow(inner);
        var pendingWhenDrawn = true;
        var drawn = 0;
        using var exposed = window.Exposed.SubscribeSafe(_ =>
        {
            pendingWhenDrawn = window.IsFramePending;
            drawn++;
        });

        window.RequestFrame();
        var asked = window.IsFramePending;
        inner.Exposed.OnNext(default);

        await Assert.That(asked).IsTrue();
        await Assert.That(inner.FramesAsked).IsEqualTo(1);
        await Assert.That(drawn).IsEqualTo(1);
        await Assert.That(pendingWhenDrawn).IsFalse();
        await Assert.That(window.IsFramePending).IsFalse();
    }

    /// <summary>Verifies that what the window is told goes to the window behind it.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_GoToTheWindowBehind(CancellationToken cancellationToken)
    {
        const uint colour = 0xFF112233;
        var inner = new FakeWindow(Width, Height) { SystemColor = colour };
        using var window = new DrivenWindow(inner);
        var tree = new ListedTree();
        TextInputState state = default;
        TextInputArea area = default;

        window.SetTitle("Driven");
        window.SetFullScreen(true);
        window.SetMaximized(true);
        window.SetSize(Width, Height);
        window.SetCursor(PointerCursor.Hand);
        window.SetClipboardText("copied");
        window.StartTextInput(in state);
        window.StopTextInput();
        window.SetTextInputArea(in area);
        window.Raise();
        window.Raise("token");
        window.BeginMove();
        window.BeginResize(default);
        window.Minimize();
        window.AskToClose();
        window.Wake();
        window.PumpEvents(0);
        window.Show();
        window.Attach(tree);

        await Assert.That(inner.Title).IsEqualTo("Driven");
        await Assert.That(inner.FullScreenAsked).IsEquivalentTo([true]);
        await Assert.That(inner.MaximizedAsked).IsEquivalentTo([true]);
        await Assert.That(inner.AskedSize.Width).IsEqualTo(Width);
        await Assert.That(inner.AskedSize.Height).IsEqualTo(Height);
        await Assert.That(inner.Cursor).IsEqualTo(PointerCursor.Hand);
        await Assert.That(window.GetClipboardText()).IsEqualTo("copied");
        await Assert.That(inner.TextInputs.Count).IsEqualTo(1 + 1);
        await Assert.That(inner.Woken).IsEqualTo(1);
        await Assert.That(inner.Pumped).IsEqualTo(1);
        await Assert.That(inner.Shown).IsTrue();
        await Assert.That(inner.Tree).IsSameReferenceAs(tree);
        await Assert.That(window.PickColor(0)).IsNotNull();
        await Assert.That(window.PickPaths(null!)).IsNull();
        await Assert.That(window.ShowMessage(null!)).IsNull();
        await Assert.That(window.SetClipboardFiles([])).IsFalse();
        await Assert.That(window.GetClipboardFiles()).IsNull();
        await Assert.That(window.SetClipboardImage(new(1, 1, new byte[sizeof(uint)]), cancellationToken)).IsFalse();
        await Assert.That(window.GetClipboardImage(cancellationToken)).IsNull();
        await Assert.That(window.StartFileDrag([])).IsFalse();
    }

    /// <summary>Verifies that disposing the window disposes the window behind it once, with its bridge when it came with one, and ends its observables.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DisposesWhatIsBehind()
    {
        var inner = new FakeWindow(Width, Height);
        var opened = new FakeWindow(Width, Height);
        var bridge = new FakeWindow(Width, Height);
        var window = new DrivenWindow(inner);
        var withBridge = new DrivenWindow(new AccessibleWindow(opened, bridge));
        var ended = false;
        using var keys = window.KeyDown.Subscribe(new CompletionObserver(() => ended = true));

        var given = window.ToAccessibleWindow();
        given.Dispose();
        window.Dispose();
        withBridge.Dispose();

        await Assert.That(given.Window).IsSameReferenceAs(window);
        await Assert.That(given.Accessibility).IsSameReferenceAs(window);
        await Assert.That(inner.IsDisposed).IsTrue();
        await Assert.That(ended).IsTrue();
        await Assert.That(withBridge.Inner).IsSameReferenceAs(opened);
        await Assert.That(opened.IsDisposed && bridge.IsDisposed).IsTrue();
        await Assert.That(static () => new DrivenWindow((IPlatformWindow)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new DrivenWindow((AccessibleWindow)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes frames asked for and drawn, and moves sent and read, in any order: a frame waits exactly from being asked for until drawn, and every move is published once.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyFramesAndMoves_ArePassedOn() =>
        Gen.Int[0, 1 + 1 + 1].Array[0, MostSteps].Sample(
            static steps =>
            {
                var inner = new FakeWindow(Width, Height);
                using var window = new DrivenWindow(inner);
                var moves = 0;
                using var moved = window.PointerMoved.SubscribeSafe(_ => moves++);
                var pending = false;
                var sent = 0;
                foreach (var step in steps)
                {
                    var move = new PointerInput(step, step, PointerButtons.None, KeyModifiers.None);
                    if (step == 0)
                    {
                        window.RequestFrame();
                        pending = true;
                    }
                    else if (step == 1)
                    {
                        inner.Exposed.OnNext(default);
                        pending = false;
                    }
                    else if (step == 1 + 1)
                    {
                        window.SendPointerMove(move);
                        sent++;
                    }
                    else
                    {
                        inner.PointerMoved.OnNext(move);
                        sent++;
                    }

                    if (window.IsFramePending != pending)
                    {
                        return false;
                    }
                }

                return moves == sent;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Notes when an observable ends.</summary>
    /// <param name="completed">Called when it ends.</param>
    private sealed class CompletionObserver(Action completed) : IObserver<KeyInput>
    {
        /// <inheritdoc/>
        public void OnCompleted() => completed();

        /// <inheritdoc/>
        public void OnError(Exception error)
        {
            // The window's observables do not fail.
        }

        /// <inheritdoc/>
        public void OnNext(KeyInput value)
        {
            // Only the end is noted.
        }
    }
}
