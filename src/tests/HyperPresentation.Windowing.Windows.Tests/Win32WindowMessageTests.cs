// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using PlatformNative = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Sends the messages Windows sends a window and checks what the window makes of them. They run only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowMessageTests
{
    /// <summary>The WM_SIZE message.</summary>
    private const uint SizeMessage = 0x0005;

    /// <summary>The WM_PAINT message.</summary>
    private const uint PaintMessage = 0x000F;

    /// <summary>The WM_CLOSE message.</summary>
    private const uint CloseMessage = 0x0010;

    /// <summary>The WM_ERASEBKGND message.</summary>
    private const uint EraseBackgroundMessage = 0x0014;

    /// <summary>The WM_SETCURSOR message.</summary>
    private const uint SetCursorMessage = 0x0020;

    /// <summary>The WM_GETOBJECT message.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The WM_KEYDOWN message.</summary>
    private const uint KeyDownMessage = 0x0100;

    /// <summary>The WM_KEYUP message.</summary>
    private const uint KeyUpMessage = 0x0101;

    /// <summary>The WM_SYSKEYDOWN message.</summary>
    private const uint SysKeyDownMessage = 0x0104;

    /// <summary>The WM_SYSKEYUP message.</summary>
    private const uint SysKeyUpMessage = 0x0105;

    /// <summary>The WM_CHAR message.</summary>
    private const uint CharacterMessage = 0x0102;

    /// <summary>The WM_MOUSEMOVE message.</summary>
    private const uint MouseMoveMessage = 0x0200;

    /// <summary>The WM_LBUTTONDOWN message.</summary>
    private const uint LeftDownMessage = 0x0201;

    /// <summary>The WM_MOUSEWHEEL message.</summary>
    private const uint MouseWheelMessage = 0x020A;

    /// <summary>The WM_DPICHANGED message.</summary>
    private const uint DpiChangedMessage = 0x02E0;

    /// <summary>The WM_DROPFILES message.</summary>
    private const uint DropFilesMessage = 0x0233;

    /// <summary>The WM_MOUSELEAVE message.</summary>
    private const uint MouseLeaveMessage = 0x02A3;

    /// <summary>The hit test code of the client area.</summary>
    private const nint ClientHit = 1;

    /// <summary>The hit test code of the title bar.</summary>
    private const nint CaptionHit = 2;

    /// <summary>The virtual key of the right arrow.</summary>
    private const nuint RightArrow = 0x27;

    /// <summary>The x coordinate sent.</summary>
    private const int PointerX = 11;

    /// <summary>The y coordinate sent.</summary>
    private const int PointerY = 22;

    /// <summary>The width sent in size messages.</summary>
    private const int NewWidth = 640;

    /// <summary>The height sent in size messages.</summary>
    private const int NewHeight = 480;

    /// <summary>The number of mouse moves sent in the pointer test.</summary>
    private const int MovesSent = 3;

    /// <summary>The number of size messages that are not minimises, sent in the size test.</summary>
    private const int ResizesSent = 2;

    /// <summary>The wheel delta of one notch up.</summary>
    private const nuint NotchUp = 120U << 16;

    /// <summary>The dots per inch that give a scale of one and a half.</summary>
    private const uint HighDpi = 144;

    /// <summary>The dots per inch that give a scale of one.</summary>
    private const uint NormalDpi = 96;

    /// <summary>The size of the header of a dropped file list.</summary>
    private const int DropHeaderSize = 20;

    /// <summary>The offset of the wide character flag in the header of a dropped file list.</summary>
    private const int DropWideOffset = 16;

    /// <summary>The GMEM_MOVEABLE and GMEM_ZEROINIT flags.</summary>
    private const uint MovableZeroed = 0x42;

    /// <summary>The distance the suggested rectangle is from the origin.</summary>
    private const int SuggestedOffset = 50;

    /// <summary>The width of the suggested rectangle.</summary>
    private const int SuggestedWidth = 900;

    /// <summary>The height of the suggested rectangle.</summary>
    private const int SuggestedHeight = 700;

    /// <summary>The number of key messages the first failure test sends.</summary>
    private const int TwoMessages = 2;

    /// <summary>A message number of the application's own, which the window leaves to Windows.</summary>
    private const uint UserMessage = 0x0400;

    /// <summary>The time a wait for events is allowed in the wait test, in milliseconds, far longer than the test may take.</summary>
    private const int LongWait = 40_000;

    /// <summary>How long a wait that returned at once may take, in milliseconds, far less than <see cref="LongWait"/>.</summary>
    private const int WaitLimit = 20_000;

    /// <summary>The PM_NOREMOVE flag.</summary>
    private const uint KeepMessage = 0;

    /// <summary>The size of a MSG on 64 bit Windows.</summary>
    private const int MessageSize = 48;

    /// <summary>The width of the padded frame in pixels.</summary>
    private const int PaddedWidth = 3;

    /// <summary>The height of the padded frame in pixels.</summary>
    private const int PaddedHeight = 2;

    /// <summary>The bytes from one row of the padded frame to the next: its width and one pixel of padding.</summary>
    private const int PaddedStride = (PaddedWidth + 1) * PixelBytes;

    /// <summary>What reading a pixel gives for a point no window drew on.</summary>
    private const uint NotDrawnOn = 0xFFFFFFFF;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The offset of the red byte in a BGRA pixel.</summary>
    private const int RedByte = 2;

    /// <summary>How much brighter each pixel of the padded frame is than the one before it.</summary>
    private const int ColorStep = 16;

    /// <summary>The blue byte of the first pixel of the padded frame.</summary>
    private const int FirstBlue = 0x30;

    /// <summary>The green byte of the first pixel of the padded frame.</summary>
    private const int FirstGreen = 0x20;

    /// <summary>The red byte of the first pixel of the padded frame.</summary>
    private const int FirstRed = 0x10;

    /// <summary>The colour of the first pixel of the second row of the padded frame, the fourth pixel counting from the first, as 0x00BBGGRR.</summary>
    private const uint SecondRowFirstColor = ((FirstBlue + (PaddedWidth * ColorStep)) << 16) | ((FirstGreen + (PaddedWidth * ColorStep)) << 8) | (FirstRed + (PaddedWidth * ColorStep));

    /// <summary>The first file dropped.</summary>
    private const string FirstDrop = @"C:\hyperpresentation\first.pdf";

    /// <summary>The second file dropped.</summary>
    private const string SecondDrop = @"C:\hyperpresentation\second file.pdf";

    /// <summary>Verifies that pointer messages become pointer events, and that the window asks to hear when the pointer leaves only once at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerMessages_BecomePointerEvents()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var events = new WindowLog(window);
        window.Show();
        var position = Pack(PointerX, PointerY);

        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, MouseLeaveMessage, 0, 0);
        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, LeftDownMessage, 0, position);
        _ = Send(window, MouseWheelMessage, NotchUp, 0);

        await Assert.That(events.Count(nameof(IPlatformWindow.PointerMoved))).IsEqualTo(MovesSent);
        await Assert.That(events.Count(nameof(IPlatformWindow.PointerLeft))).IsEqualTo(1);
        await Assert.That(events.Reports).Contains(new WindowReport(nameof(IPlatformWindow.PointerDown), new PointerInput(PointerX, PointerY, PointerButtons.Left, KeyModifiers.None)));
        await Assert.That(events.Reports).Contains(new WindowReport(nameof(IPlatformWindow.Scrolled), new ScrollInput(0, 1, KeyModifiers.None)));
    }

    /// <summary>Verifies a close sent before anything follows the window, as while it is opening, is reported once something does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ACloseBeforeAnythingFollows_IsKept()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

        _ = Send(window, CloseMessage, 0, 0);
        window.PumpEvents(0);
        using var events = new WindowLog(window);
        window.PumpEvents(0);
        window.PumpEvents(0);

        await Assert.That(events.Count(nameof(IPlatformWindow.CloseRequested))).IsEqualTo(1);
    }

    /// <summary>Verifies that the input method is answered from the text a window was told about, until typing stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InputMethodRequests_AreAnsweredFromTheTextToldToTheWindow()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var state = new TextInputState(new(1, 1, 1, 1), TextContentPurpose.Normal, TextContentHints.None) with { SurroundingText = "word" };

        window.StartTextInput(state);
        var answered = Send(window, Win32InputMethod.Request, (nuint)Win32InputMethod.DocumentFeedRequest, 0);
        window.StopTextInput();
        var stopped = Send(window, Win32InputMethod.Request, (nuint)Win32InputMethod.DocumentFeedRequest, 0);

        await Assert.That(answered).IsNotEqualTo((nint)0);
        await Assert.That(stopped).IsEqualTo((nint)0);
    }

    /// <summary>Verifies that key and character messages become key and text events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyMessages_BecomeKeyAndTextEvents()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var events = new WindowLog(window);

        _ = Send(window, KeyDownMessage, RightArrow, 0);
        _ = Send(window, KeyUpMessage, RightArrow, 0);
        _ = Send(window, SysKeyDownMessage, RightArrow, 0);
        _ = Send(window, SysKeyUpMessage, RightArrow, 0);
        _ = Send(window, CharacterMessage, 'x', 0);

        WindowReport down = new(nameof(IPlatformWindow.KeyDown), new KeyInput(Key.Right, KeyModifiers.None));
        WindowReport up = new(nameof(IPlatformWindow.KeyUp), new KeyInput(Key.Right, KeyModifiers.None));
        WindowReport typed = new(nameof(IPlatformWindow.TextInput), new TypedCharacter(new('x'), KeyModifiers.None));
        await Assert.That(events.Reports).IsEquivalentTo([down, up, down, up, typed], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies that a size message resizes the drawing area, that a minimise does not, and that a window of no size draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SizeMessages_ResizeTheDrawingArea()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var events = new WindowLog(window);

        _ = Send(window, SizeMessage, 0, Pack(NewWidth, NewHeight));
        var resized = window.ClientSize;
        _ = Send(window, SizeMessage, 1, Pack(1, 1));
        var afterMinimise = window.ClientSize;
        _ = Send(window, SizeMessage, 0, 0);
        window.Backend.BeginFrame().Dispose();
        SurfaceSize expected = new(NewWidth, NewHeight);

        await Assert.That(resized).IsEqualTo(expected);
        await Assert.That(afterMinimise).IsEqualTo(resized);
        await Assert.That(window.ClientSize.IsEmpty).IsTrue();
        await Assert.That(events.Count(nameof(IPlatformWindow.Resized))).IsEqualTo(ResizesSent);
    }

    /// <summary>Verifies that a paint message is an exposure, that a close message is a request and leaves the window open, and that the background is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PaintAndCloseMessages_AreReportedToTheApp()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var events = new WindowLog(window);
        window.Show();

        _ = Send(window, PaintMessage, 0, 0);
        _ = Send(window, CloseMessage, 0, 0);
        var erased = Send(window, EraseBackgroundMessage, 0, 0);
        _ = Send(window, KeyDownMessage, RightArrow, 0);

        await Assert.That(events.Count(nameof(IPlatformWindow.Exposed))).IsGreaterThan(0);
        await Assert.That(events.Count(nameof(IPlatformWindow.CloseRequested))).IsGreaterThan(0);
        await Assert.That(erased).IsEqualTo((nint)1);
        await Assert.That(events.Count(nameof(IPlatformWindow.KeyDown))).IsGreaterThan(0);
    }

    /// <summary>Verifies that the window sets its own cursor over its client area and leaves the rest to Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CursorMessages_SetTheCursorOverTheClientArea()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        window.SetCursor(PointerCursor.Text);

        var client = Send(window, SetCursorMessage, (nuint)window.WindowHandle, ClientHit);
        _ = Send(window, SetCursorMessage, (nuint)window.WindowHandle, CaptionHit);

        await Assert.That(client).IsEqualTo((nint)1);
    }

    /// <summary>Verifies that the window passes the request for its accessible object to a bridge that can answer it, and lets the others pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AccessibleObjectRequests_GoToTheBridge()
    {
        var bridge = new AnsweringAccessibilityBridge { Answers = true };
        using var window = new Win32Window(RenderBackendPreference.Cpu, bridge);

        var answered = Send(window, GetObjectMessage, 0, 1);
        bridge.Answers = false;
        var passed = Send(window, GetObjectMessage, 0, 1);
        using var plain = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var unbridged = Send(plain, GetObjectMessage, 0, 1);

        await Assert.That(answered).IsEqualTo(AnsweringAccessibilityBridge.Answer);
        await Assert.That(bridge.Window).IsEqualTo(window.WindowHandle);
        await Assert.That(passed).IsEqualTo(unbridged);
    }

    /// <summary>Verifies that the files dropped on the window are reported with their paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DroppedFiles_AreReported()
    {
        List<string[]> drops = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.FileDrops.Subscribe(drops.Add);

        _ = Send(window, DropFilesMessage, (nuint)BuildDrop(FirstDrop, SecondDrop), 0);

        await Assert.That(drops.Single()).IsEquivalentTo([FirstDrop, SecondDrop]);
    }

    /// <summary>Verifies that a change of display scale changes the window's scale, takes the suggested rectangle when there is one, and tells the app to lay out again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DpiChanges_ChangeTheScale()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var events = new WindowLog(window);
        var suggested = GCHandle.Alloc(new[] { SuggestedOffset, SuggestedOffset, SuggestedOffset + SuggestedWidth, SuggestedOffset + SuggestedHeight }, GCHandleType.Pinned);
        try
        {
            _ = Send(window, DpiChangedMessage, HighDpi | (HighDpi << 16), suggested.AddrOfPinnedObject());
            var scaled = window.Scale;
            var scaledSize = window.ClientSize;
            events.Reports.Clear();
            _ = Send(window, DpiChangedMessage, NormalDpi | (NormalDpi << 16), 0);

            await Assert.That(scaled).IsEqualTo(DisplayScale.FromDpi(HighDpi));
            await Assert.That(scaledSize.IsEmpty).IsFalse();
            await Assert.That(window.Scale).IsEqualTo(DisplayScale.FromDpi(NormalDpi));
            await Assert.That(events.Reports.Single().Name).IsEqualTo(nameof(IPlatformWindow.Resized));
        }
        finally
        {
            suggested.Free();
        }
    }

    /// <summary>
    /// Verifies that an exception from the app's code, which runs below Windows' native frames, does not end the process: the window answers
    /// the message itself, and the exception is thrown from the next pump of the window's events, once.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppFailureInAMessage_IsThrownFromThePumpOnce()
    {
        var failure = new InvalidOperationException("The app failed while handling a key.");
        var observer = new FailingWindowObserver<KeyInput>(failure);
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.KeyDown.Subscribe(observer);

        _ = Send(window, KeyDownMessage, RightArrow, 0);
        var thrown = Caught(() => window.PumpEvents(0));
        var thrownAgain = Caught(() => window.PumpEvents(0));
        _ = Send(window, KeyDownMessage, RightArrow, 0);

        using (Assert.Multiple())
        {
            await Assert.That(thrown).IsSameReferenceAs(failure);
            await Assert.That(thrownAgain).IsNull();
            await Assert.That(observer.Seen).IsEqualTo(TwoMessages);
        }
    }

    /// <summary>Verifies that when several messages fail before the pump runs, the first failure is the one thrown and the others are dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SeveralAppFailures_ThrowTheFirstFromThePump()
    {
        var first = new InvalidOperationException("The first failure.");
        var second = new ArgumentException("The second failure.");
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.KeyDown.Subscribe(new FailingWindowObserver<KeyInput>(first, second));

        _ = Send(window, KeyDownMessage, RightArrow, 0);
        _ = Send(window, KeyDownMessage, RightArrow, 0);
        var thrown = Caught(() => window.PumpEvents(0));
        var thrownAgain = Caught(() => window.PumpEvents(0));

        await Assert.That(thrown).IsSameReferenceAs(first);
        await Assert.That(thrownAgain).IsNull();
    }

    /// <summary>Verifies that a failure in a message the pump itself dispatches is thrown from that pump, and the messages after it wait for the next one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppFailureInAPostedMessage_IsThrownFromTheSamePump()
    {
        var failure = new InvalidOperationException("The app failed while handling a posted key.");
        var observer = new FailingWindowObserver<KeyInput>(failure);
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.KeyDown.Subscribe(observer);

        _ = PlatformNative.PostMessage((nint)window.WindowHandle, KeyDownMessage, RightArrow, 0);
        _ = PlatformNative.PostMessage((nint)window.WindowHandle, KeyDownMessage, RightArrow, 0);
        var thrown = Caught(() => window.PumpEvents(0));
        var seenByThatPump = observer.Seen;
        var thrownLater = Caught(() => window.PumpEvents(0));

        using (Assert.Multiple())
        {
            await Assert.That(thrown).IsSameReferenceAs(failure);
            await Assert.That(seenByThatPump).IsEqualTo(1);
            await Assert.That(thrownLater).IsSameReferenceAs(failure);
        }
    }

    /// <summary>
    /// Verifies that waiting for events returns at once when input is queued that the window's own peek already saw, instead of
    /// sleeping out the timeout: without the flag that says so, Windows wakes the wait only for input that arrives after the peek.
    /// </summary>
    /// <param name="cancellationToken">Cancels the test when its timeout passes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(60_000)]
    public async Task PumpEvents_WithInputAlreadySeen_DoesNotSleepTheTimeout(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        _ = PlatformNative.PostMessage((nint)window.WindowHandle, UserMessage, 0, 0);
        PeekWithoutRemoving((nint)window.WindowHandle);

        var started = Stopwatch.GetTimestamp();
        window.PumpEvents(LongWait);
        var waited = Stopwatch.GetElapsedTime(started);

        await Assert.That(waited).IsLessThan(TimeSpan.FromMilliseconds(WaitLimit));
    }

    /// <summary>Verifies that a frame whose rows are padded is shown row by row, with the padding left out, and a frame that is too short for its rows is not shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Present_PaddedRows_AreShownWithoutShear()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test("This session has no desktop for a window to show frames on.");
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        window.Show();
        var frame = PaddedFrame();

        window.Present(frame, new(PaddedWidth, PaddedHeight), PaddedStride);
        var secondRowFirstPixel = ReadPixel(window, 0, 1);
        window.Present(frame.AsSpan(0, PaddedStride), new(PaddedWidth, PaddedHeight), PaddedStride);
        window.Present(frame, new(PaddedWidth, PaddedHeight), PaddedStride - 1);

        if (secondRowFirstPixel == NotDrawnOn)
        {
            Skip.Test("The window is not shown, so its pixels cannot be read back.");
            return;
        }

        await Assert.That(secondRowFirstPixel).IsEqualTo(SecondRowFirstColor);
    }

    /// <summary>Builds the memory block Windows gives a window for a drop of files.</summary>
    /// <param name="paths">The files' paths.</param>
    /// <returns>The block's handle, which the window frees.</returns>
    internal static unsafe nint BuildDrop(params string[] paths)
    {
        var characters = paths.Sum(static path => path.Length + 1) + 1;
        var handle = PlatformNative.GlobalAlloc(MovableZeroed, (nuint)(DropHeaderSize + (characters * sizeof(char))));
        var block = (byte*)PlatformNative.GlobalLock(handle);
        *(int*)block = DropHeaderSize;
        *(int*)(block + DropWideOffset) = 1;
        var names = new Span<char>(block + DropHeaderSize, characters);
        var at = 0;
        foreach (var path in paths)
        {
            path.CopyTo(names[at..]);
            at += path.Length + 1;
        }

        _ = PlatformNative.GlobalUnlock(handle);
        return handle;
    }

    /// <summary>Runs an action and gives the exception it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or <see langword="null"/> when the action finished.</returns>
    private static Exception? Caught(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Looks at the next message of a window's queue without taking it, which marks the queue's input as seen.</summary>
    /// <param name="window">The window.</param>
    private static void PeekWithoutRemoving(nint window)
    {
        Span<byte> message = stackalloc byte[MessageSize];
        _ = PlatformNative.PeekMessage(message, window, 0, 0, KeepMessage);
    }

    /// <summary>Builds a frame of three by two pixels whose rows are four pixels apart, with white padding after each row and a different colour for every pixel.</summary>
    /// <returns>The frame as BGRA bytes.</returns>
    private static byte[] PaddedFrame()
    {
        var frame = new byte[PaddedStride * PaddedHeight];
        frame.AsSpan().Fill(byte.MaxValue);
        for (var row = 0; row < PaddedHeight; row++)
        {
            for (var column = 0; column < PaddedWidth; column++)
            {
                var at = (row * PaddedStride) + (column * PixelBytes);
                var step = ((row * PaddedWidth) + column) * ColorStep;
                frame[at] = (byte)(FirstBlue + step);
                frame[at + 1] = (byte)(FirstGreen + step);
                frame[at + RedByte] = (byte)(FirstRed + step);
            }
        }

        return frame;
    }

    /// <summary>Reads the colour of a pixel of a window's client area.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The colour as 0x00BBGGRR, or <see cref="NotDrawnOn"/>.</returns>
    private static uint ReadPixel(Win32Window window, int x, int y)
    {
        var deviceContext = PlatformNative.GetDeviceContext((nint)window.WindowHandle);
        var color = NativeMethods.GetPixel(deviceContext, x, y);
        _ = PlatformNative.ReleaseDeviceContext((nint)window.WindowHandle, deviceContext);
        return color;
    }

    /// <summary>Packs two coordinates into a message parameter.</summary>
    /// <param name="x">The first coordinate.</param>
    /// <param name="y">The second coordinate.</param>
    /// <returns>The parameter.</returns>
    private static nint Pack(int x, int y) => (nint)(((uint)y << 16) | (ushort)x);

    /// <summary>Sends a message to a window and waits for its answer.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The window's answer.</returns>
    private static nint Send(Win32Window window, uint message, nuint primary, nint secondary) => NativeMethods.SendMessage((nint)window.WindowHandle, message, primary, secondary);
}
