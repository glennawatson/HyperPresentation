// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Sends the messages Windows sends a window and checks what the window makes of them. They run only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Win32WindowMessageTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Win32 windows only run on Windows.";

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

    /// <summary>The first file dropped.</summary>
    private const string FirstDrop = @"C:\hyperpresentation\first.pdf";

    /// <summary>The second file dropped.</summary>
    private const string SecondDrop = @"C:\hyperpresentation\second file.pdf";

    /// <summary>Verifies that pointer messages become pointer events, and that the window asks to hear when the pointer leaves only once at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerMessages_BecomePointerEvents()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.Events.Subscribe(events.Add);
        window.Show();
        var position = Pack(PointerX, PointerY);

        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, MouseLeaveMessage, 0, 0);
        _ = Send(window, MouseMoveMessage, 0, position);
        _ = Send(window, LeftDownMessage, 0, position);
        _ = Send(window, MouseWheelMessage, NotchUp, 0);

        await Assert.That(events.Count(static e => e.Kind == WindowEventKind.PointerMoved)).IsEqualTo(MovesSent);
        await Assert.That(events.Count(static e => e.Kind == WindowEventKind.PointerLeft)).IsEqualTo(1);
        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.PointerDown && e.X == PointerX && e.Y == PointerY && e.Buttons == PointerButtons.Left)).IsTrue();
        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.Scrolled && e.Y == WindowEvent.ScrollNotch)).IsTrue();
    }

    /// <summary>Verifies a close sent before anything follows the window, as while it is opening, is reported once something does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ACloseBeforeAnythingFollows_IsKept()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

        _ = Send(window, CloseMessage, 0, 0);
        window.PumpEvents(0);
        using var subscription = window.Events.Subscribe(events.Add);
        window.PumpEvents(0);
        window.PumpEvents(0);

        await Assert.That(events.Count(static e => e.Kind == WindowEventKind.CloseRequested)).IsEqualTo(1);
    }

    /// <summary>Verifies that key and character messages become key and text events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyMessages_BecomeKeyAndTextEvents()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.Events.Subscribe(events.Add);

        _ = Send(window, KeyDownMessage, RightArrow, 0);
        _ = Send(window, CharacterMessage, 'x', 0);

        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.KeyDown && e.Key == Key.Right)).IsTrue();
        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.TextInput && e.Code == 'x')).IsTrue();
    }

    /// <summary>Verifies that a size message resizes the drawing area, that a minimise does not, and that a window of no size draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SizeMessages_ResizeTheDrawingArea()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.Events.Subscribe(events.Add);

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
        await Assert.That(events.Count(static e => e.Kind == WindowEventKind.Resized)).IsEqualTo(ResizesSent);
    }

    /// <summary>Verifies that a paint message is an exposure, that a close message is a request and leaves the window open, and that the background is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PaintAndCloseMessages_AreReportedToTheApp()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.Events.Subscribe(events.Add);
        window.Show();

        _ = Send(window, PaintMessage, 0, 0);
        _ = Send(window, CloseMessage, 0, 0);
        var erased = Send(window, EraseBackgroundMessage, 0, 0);
        _ = Send(window, KeyDownMessage, RightArrow, 0);

        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.Exposed)).IsTrue();
        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.CloseRequested)).IsTrue();
        await Assert.That(erased).IsEqualTo((nint)1);
        await Assert.That(events.Exists(static e => e.Kind == WindowEventKind.KeyDown)).IsTrue();
    }

    /// <summary>Verifies that the window sets its own cursor over its client area and leaves the rest to Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CursorMessages_SetTheCursorOverTheClientArea()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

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
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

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
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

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
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        List<WindowEvent> events = [];
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var subscription = window.Events.Subscribe(events.Add);
        var suggested = GCHandle.Alloc(new[] { SuggestedOffset, SuggestedOffset, SuggestedOffset + SuggestedWidth, SuggestedOffset + SuggestedHeight }, GCHandleType.Pinned);
        try
        {
            _ = Send(window, DpiChangedMessage, HighDpi | (HighDpi << 16), suggested.AddrOfPinnedObject());
            var scaled = window.Scale;
            var scaledSize = window.ClientSize;
            events.Clear();
            _ = Send(window, DpiChangedMessage, NormalDpi | (NormalDpi << 16), 0);

            await Assert.That(scaled).IsEqualTo(DisplayScale.FromDpi(HighDpi));
            await Assert.That(scaledSize.IsEmpty).IsFalse();
            await Assert.That(window.Scale).IsEqualTo(DisplayScale.FromDpi(NormalDpi));
            await Assert.That(events.Single().Kind).IsEqualTo(WindowEventKind.Resized);
        }
        finally
        {
            suggested.Free();
        }
    }

    /// <summary>Builds the memory block Windows gives a window for a drop of files.</summary>
    /// <param name="paths">The files' paths.</param>
    /// <returns>The block's handle, which the window frees.</returns>
    internal static unsafe nint BuildDrop(params string[] paths)
    {
        var characters = paths.Sum(static path => path.Length + 1) + 1;
        var handle = HyperPresentation.Platform.Windows.Win32.NativeMethods.GlobalAlloc(MovableZeroed, (nuint)(DropHeaderSize + (characters * sizeof(char))));
        var block = HyperPresentation.Platform.Windows.Win32.NativeMethods.GlobalLock(handle);
        *(int*)block = DropHeaderSize;
        *(int*)(block + DropWideOffset) = 1;
        var names = new Span<char>(block + DropHeaderSize, characters);
        var at = 0;
        foreach (var path in paths)
        {
            path.CopyTo(names[at..]);
            at += path.Length + 1;
        }

        _ = HyperPresentation.Platform.Windows.Win32.NativeMethods.GlobalUnlock(handle);
        return handle;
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
