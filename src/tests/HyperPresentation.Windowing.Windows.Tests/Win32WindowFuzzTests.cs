// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using PlatformNative = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Makes generated runs of calls on a real Win32 window and sends it generated messages, drops of files and changes of display
/// scale, under each render backend preference. Skips without a desktop.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowFuzzTests
{
    /// <summary>Why the test skips without a desktop.</summary>
    private const string NeedsADesktop = "Win32 windows need a Windows desktop.";

    /// <summary>The windows made.</summary>
    private const int WindowRuns = 60;

    /// <summary>The most calls on one window.</summary>
    private const int MostSteps = 24;

    /// <summary>The longest text set or copied.</summary>
    private const int LongestText = 24;

    /// <summary>The largest width or height asked for.</summary>
    private const int MostSide = 640;

    /// <summary>The odd width a CI run found trouble with.</summary>
    private const int OddSide = 397;

    /// <summary>The keys held in that run: Shift, bit 0, and Alt, bit 2.</summary>
    private const int ShiftAndAlt = 5;

    /// <summary>The smallest number asked for, which a size refuses.</summary>
    private const int LeastSide = -8;

    /// <summary>The least dots per inch a change of scale gives.</summary>
    private const int LeastDpi = 48;

    /// <summary>A mask that keeps the dots per inch added to the least small.</summary>
    private const int DpiSpan = 0x1FF;

    /// <summary>The message that takes the files dropped on a window.</summary>
    private const uint DropFilesMessage = 0x0233;

    /// <summary>The message that tells a window its display scale changed.</summary>
    private const uint DpiChangedMessage = 0x02E0;

    /// <summary>The command that minimises a window.</summary>
    private const int MinimiseCommand = 2;

    /// <summary>The longest a pump waits, in milliseconds.</summary>
    private const int LongestWait = 3;

    /// <summary>The message that asks a window to close.</summary>
    private const uint CloseMessage = 0x0010;

    /// <summary>The most times a window is asked to close, and pumped, before anything follows it.</summary>
    private const int MostCloses = 3;

    /// <summary>The message that gives a window its new size.</summary>
    private const uint SizeMessage = 0x0005;

    /// <summary>The message that asks a window for its accessible object.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The message that asks for the pointer to be drawn.</summary>
    private const uint SetCursorMessage = 0x0020;

    /// <summary>The parameter of that message when the pointer is over the window's own area.</summary>
    private const nint OverClientArea = 0x02000001;

    /// <summary>The keys of the keyboard's state table.</summary>
    private const int Keys = 256;

    /// <summary>The bit of a key state that says the key is down.</summary>
    private const byte Down = 0x80;

    /// <summary>The first of the Shift, Control and Alt keys, which are numbered in turn.</summary>
    private const int FirstModifierKey = 0x10;

    /// <summary>The modifier keys.</summary>
    private const int ModifierKeys = 3;

    /// <summary>The first of the left Shift, left Control and left Alt keys, which are numbered two apart.</summary>
    private const int FirstLeftModifierKey = 0xA0;

    /// <summary>How far apart the left keys of Shift, Control and Alt are numbered.</summary>
    private const int LeftModifierStride = 2;

    /// <summary>The ways a suggested rectangle is given with a change of scale.</summary>
    private const int Halves = 2;

    /// <summary>How close the scale read back must be.</summary>
    private const double ScaleTolerance = 1.0 / LeastDpi / LeastDpi;

    /// <summary>The corners of a suggested rectangle.</summary>
    private const int RectInts = 4;

    /// <summary>The messages a window is sent: size, paint, close, the background, the cursor, objects, keys, characters and the pointer.</summary>
    private static readonly uint[] Messages =
    [
        0x0005, 0x000F, 0x0010, 0x0014, 0x0020, 0x003D, 0x0007, 0x0008, 0x0100, 0x0101, 0x0102, 0x0104,
        0x0200, 0x0201, 0x0202, 0x0203, 0x0204, 0x0205, 0x0207, 0x0208, 0x020A, 0x020E, 0x02A3,
    ];

    /// <summary>What a step does.</summary>
    private enum Call
    {
        /// <summary>Names the window.</summary>
        Title = 0,

        /// <summary>Asks for a size.</summary>
        Size = 1,

        /// <summary>Maximises or restores.</summary>
        Maximise = 2,

        /// <summary>Fills the screen or leaves.</summary>
        FullScreen = 3,

        /// <summary>Picks a pointer shape.</summary>
        Cursor = 4,

        /// <summary>Brings the window to the front.</summary>
        Raise = 5,

        /// <summary>Minimises the window.</summary>
        Minimise = 6,

        /// <summary>Shows the window.</summary>
        Show = 7,

        /// <summary>Asks for a frame.</summary>
        Frame = 8,

        /// <summary>Wakes the pump.</summary>
        Wake = 9,

        /// <summary>Copies text and reads it.</summary>
        Clipboard = 10,

        /// <summary>Draws a frame.</summary>
        Draw = 11,

        /// <summary>Sends a message.</summary>
        Message = 12,

        /// <summary>Changes the display scale.</summary>
        Scale = 13,

        /// <summary>Drops files on the window.</summary>
        Drop = 14,

        /// <summary>Holds or lets go of Shift, Control and Alt.</summary>
        Keyboard = 15,

        /// <summary>Closes the window.</summary>
        Close = 16,
    }

    /// <summary>Gets a generator of steps.</summary>
    private static Gen<Step> Steps => Gen.Select(
        Gen.Frequency(
            (FuzzCounts.Common, Gen.Int[0, (int)Call.Keyboard].Select(static call => (Call)call)),
            (FuzzCounts.Common, Gen.OneOf(Gen.Const(Call.Message), Gen.Const(Call.FullScreen))),
            (FuzzCounts.Rare, Gen.Const(Call.Close))),
        Gen.OneOf(Gen.Const(0), Gen.Int[LeastSide, MostSide]),
        Gen.OneOf(Gen.Const(0), Gen.Int[LeastSide, MostSide]),
        Gen.String[Gen.Char['\u0001', '\u2FFF'], 0, LongestText],
        Gen.Int[0, Messages.Length - 1],
        static (call, first, second, text, message) => new Step(call, first, second, text, message));

    /// <summary>Any run of calls and messages leaves a window that still answers, and drops arrive as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfCalls_LeavesAWorkingWindow()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        // A run can copy to the desktop clipboard, which the test run of the other target framework shares.
        using var gate = await ClipboardGate.EnterAsync();
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, (int)RenderBackendPreference.Vulkan], Gen.Bool, Steps.Array[1, MostSteps]).Sample(
            (preference, answering, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run((RenderBackendPreference)preference, answering, steps);
            },
            iter: WindowRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(WindowRuns);
    }

    /// <summary>Frames of any size, empty ones included, reach a window drawing on the CPU, and any keys held are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameAndKeys_AreTaken()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var checkedCases = 0;
        var bridge = new AnsweringAccessibilityBridge();
        using var window = new Win32Window(RenderBackendPreference.Cpu, bridge);
        Gen.Select(Gen.OneOf(Gen.Const(0), Gen.Int[1, MostSide]), Gen.UInt, Gen.Int[0, (1 << ModifierKeys) - 1], Gen.Bool).Sample(
            (side, color, held, answers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return TakesFrameAndKeys(window, bridge, side, color, held, answers);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// A frame of an odd width, with Shift and Alt held, reaches the window. This is the case a CI run found with seed e0LGHLJn5i-w,
    /// kept as an example so it runs every time.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AFrameOfOddWidthWithKeysHeld_IsTaken()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var bridge = new AnsweringAccessibilityBridge();
        using var window = new Win32Window(RenderBackendPreference.Cpu, bridge);

        await Assert.That(TakesFrameAndKeys(window, bridge, OddSide, 0, ShiftAndAlt, true)).IsTrue();
    }

    /// <summary>Any backend preference opens a window through the platform, with and without a logger.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPreference_OpensThroughThePlatform()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, (int)RenderBackendPreference.Vulkan], Gen.Bool).Sample(
            (preference, logged) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var opened = logged
                    ? WindowsPlatform.Open((RenderBackendPreference)preference, NullLogger.Instance)
                    : WindowsPlatform.Open((RenderBackendPreference)preference);
                return opened.Window.NativeHandle != 0 && !opened.Window.ClientSize.IsEmpty;
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>However often a window is asked to close and read before anything follows it, the request is reported exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCloseBeforeTheWindowIsFollowed_IsReportedOnce()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostCloses], Gen.Int[1, MostCloses], Gen.Int[0, (int)RenderBackendPreference.Vulkan]).Sample(
            (asked, pumps, preference) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new Win32Window((RenderBackendPreference)preference, new RecordingAccessibilityBridge());
                for (var i = 0; i < asked; i++)
                {
                    _ = NativeMethods.SendMessage((nint)window.WindowHandle, CloseMessage, 0, 0);
                }

                for (var i = 0; i < pumps; i++)
                {
                    window.PumpEvents(0);
                }

                var reported = 0;
                using var seen = window.CloseRequested.Subscribe(_ => reported++);
                for (var i = 0; i <= pumps; i++)
                {
                    window.PumpEvents(0);
                }

                return reported == 1;
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Answers a request for the window's elements, sizes the window, draws one frame and reads the keys held.</summary>
    /// <param name="window">The window, which draws on the CPU.</param>
    /// <param name="bridge">The window's bridge.</param>
    /// <param name="side">The width and height the window is told it has.</param>
    /// <param name="color">The colour the frame is cleared to.</param>
    /// <param name="held">A bit for each of Shift, Control and Alt.</param>
    /// <param name="answers">Whether the bridge takes the request for the elements.</param>
    /// <returns><see langword="true"/> when the answer, the keys and the size were as given.</returns>
    private static bool TakesFrameAndKeys(Win32Window window, AnsweringAccessibilityBridge bridge, int side, uint color, int held, bool answers)
    {
        bridge.Answers = answers;
        var answered = NativeMethods.SendMessage((nint)window.WindowHandle, GetObjectMessage, 0, 0);
        if (answers != (answered == AnsweringAccessibilityBridge.Answer))
        {
            return Mismatch($"the bridge was asked to answer={answers} and the window replied {answered}");
        }

        _ = NativeMethods.SendMessage((nint)window.WindowHandle, SizeMessage, 0, (side << 16) | side);
        using (var pass = window.Backend.BeginFrame())
        {
            pass.Clear(color);
        }

        HoldModifiers(held);
        var expected = ((held & 1) != 0 ? KeyModifiers.Shift : KeyModifiers.None)
            | ((held & (1 << 1)) != 0 ? KeyModifiers.Control : KeyModifiers.None)
            | ((held & (1 << (1 + 1))) != 0 ? KeyModifiers.Alt : KeyModifiers.None);
        var read = Win32Cursors.Modifiers();
        HoldModifiers(0);
        return read == expected
            ? window.ClientSize.Width == side || Mismatch($"the window was told a width of {side} and reports {window.ClientSize.Width}")
            : Mismatch($"the keys held were {expected} and the window read {read}");
    }

    /// <summary>Writes what differed to the test's output, which TUnit shows with a failed test.</summary>
    /// <param name="reason">What differed.</param>
    /// <returns><see langword="false"/>, for the property to answer with.</returns>
    private static bool Mismatch(string reason)
    {
        TestContext.Current?.Output.WriteLine(reason);
        return false;
    }

    /// <summary>Runs one sequence of steps on a new window.</summary>
    /// <param name="preference">The backend asked for.</param>
    /// <param name="answering">Whether the window's bridge takes the requests for its elements.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the window kept answering sensibly.</returns>
    private static bool Run(RenderBackendPreference preference, bool answering, Step[] steps)
    {
        IAccessibilityBridge bridge = answering ? new AnsweringAccessibilityBridge { Answers = true } : new RecordingAccessibilityBridge();
        using var window = new Win32Window(preference, bridge);
        List<string[]> drops = [];
        using var events = new WindowLog(window);
        using var dropped = window.FileDrops.Subscribe(drops.Add);
        var open = true;
        foreach (var step in steps)
        {
            if (step.Call == Call.Close)
            {
                window.Close();
                open = false;
            }
            else if (!Holds(window, step, drops, events.Reports, open))
            {
                return Failed(window, step, $"the step's result was wrong: open={open}, drops={drops.Count}, last report {events.Reports.LastOrDefault()}");
            }

            if (window.ClientSize.Width < 0 || window.ClientSize.Height < 0 || window.Scale <= 0)
            {
                return Failed(window, step, "the window's size or scale was out of range");
            }

            _ = window.ScreenOrigin;
            _ = window.IsMaximized;
        }

        HoldModifiers(0);
        return window.NativeHandle != 0;
    }

    /// <summary>Writes what was wrong to the test's output, which TUnit shows with a failed test.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step that failed.</param>
    /// <param name="reason">What was wrong.</param>
    /// <returns><see langword="false"/>, for the property to answer with.</returns>
    private static bool Failed(Win32Window window, Step step, string reason)
    {
        TestContext.Current?.Output.WriteLine($"{reason}; {step}; size {window.ClientSize}, scale {window.Scale}");
        return false;
    }

    /// <summary>Makes a step and checks what it reported.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    /// <param name="drops">The drops seen so far.</param>
    /// <param name="reports">What the window reported so far.</param>
    /// <param name="open">Whether the window is still open.</param>
    /// <returns><see langword="true"/> when what came back was right.</returns>
    private static bool Holds(Win32Window window, Step step, List<string[]> drops, List<WindowReport> reports, bool open) =>
        Make(window, step, drops, open) && (!open || step.Call != Call.Scale || reports is [.., { Name: nameof(IPlatformWindow.Resized) }]);

    /// <summary>
    /// Sets which of Shift, Control and Alt this thread sees held. Each is set as the key that does not tell left from right and as
    /// its left key, so the table agrees with itself however Windows combines them.
    /// </summary>
    /// <param name="held">A bit for each.</param>
    private static void HoldModifiers(int held)
    {
        unsafe
        {
            var states = stackalloc byte[Keys];
            new Span<byte>(states, Keys).Clear();
            for (var key = 0; key < ModifierKeys; key++)
            {
                var state = (held & (1 << key)) != 0 ? Down : (byte)0;
                states[FirstModifierKey + key] = state;
                states[FirstLeftModifierKey + (key * LeftModifierStride)] = state;
            }

            _ = NativeMethods.SetKeyboardState(states);
        }
    }

    /// <summary>Makes one step.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    /// <param name="drops">The drops seen so far.</param>
    /// <param name="open">Whether the window is still open.</param>
    /// <returns><see langword="true"/> when what came back was right.</returns>
    private static bool Make(Win32Window window, Step step, List<string[]> drops, bool open)
    {
        var even = (step.First & 1) == 0;
        switch (step.Call)
        {
            case Call.Title:
            {
                window.SetTitle(step.Text);
                break;
            }

            case Call.Size:
            {
                window.SetSize(step.First, step.Second);
                break;
            }

            case Call.Maximise:
            {
                window.SetMaximized(even);
                break;
            }

            case Call.FullScreen:
            {
                window.SetFullScreen(even);
                break;
            }

            case Call.Cursor:
            {
                window.SetCursor((PointerCursor)(step.First % Messages.Length));
                break;
            }

            case Call.Raise:
            {
                if (even)
                {
                    _ = PlatformNative.ShowWindow((nint)window.WindowHandle, MinimiseCommand);
                }

                window.Raise();
                break;
            }

            case Call.Minimise:
            {
                _ = PlatformNative.ShowWindow((nint)window.WindowHandle, MinimiseCommand);
                break;
            }

            default:
            {
                return MakePumped(window, step, drops, open);
            }
        }

        return true;
    }

    /// <summary>Makes a step that pumps messages or needs an open window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    /// <param name="drops">The drops seen so far.</param>
    /// <param name="open">Whether the window is still open.</param>
    /// <returns><see langword="true"/> when what came back was right.</returns>
    private static bool MakePumped(Win32Window window, Step step, List<string[]> drops, bool open)
    {
        switch (step.Call)
        {
            case Call.Keyboard:
            {
                HoldModifiers(step.First);
                break;
            }

            case Call.Show:
            {
                window.Show();
                window.PumpEvents(0);
                break;
            }

            case Call.Frame:
            {
                window.RequestFrame();
                window.PumpEvents(0);
                break;
            }

            case Call.Wake:
            {
                window.Wake();
                window.PumpEvents(Math.Clamp(step.First, 0, LongestWait));
                break;
            }

            case Call.Clipboard:
            {
                window.SetClipboardText(step.Text);
                _ = window.GetClipboardText();
                break;
            }

            default:
            {
                return !open || Reach(window, step, drops);
            }
        }

        return true;
    }

    /// <summary>Draws to an open window or sends it a message.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    /// <param name="drops">The drops seen so far.</param>
    /// <returns><see langword="true"/> when what came back was right.</returns>
    private static bool Reach(Win32Window window, Step step, List<string[]> drops)
    {
        var handle = (nint)window.WindowHandle;
        var first = Math.Abs(step.First);
        var second = Math.Abs(step.Second);
        switch (step.Call)
        {
            case Call.Draw:
            {
                // A window shrunk to nothing has no frame to present; one of any other size has one.
                var side = (step.Second & 1) == 0 ? 0 : 1 + (first % MostSide);
                _ = NativeMethods.SendMessage(handle, SizeMessage, 0, (side << 16) | side);
                using var pass = window.Backend.BeginFrame();
                pass.Clear((uint)step.First);
                pass.FillRect(new(0, 0, first, second), (uint)step.Second);
                return true;
            }

            case Call.Scale:
            {
                return Rescale(window, first, second);
            }

            case Call.Drop:
            {
                return DropFiles(window, step.Text, drops);
            }

            default:
            {
                var message = Messages[step.Message];
                var packed = message == SetCursorMessage && (first & 1) == 0 ? OverClientArea : (nint)(((uint)second << 16) | (ushort)first);
                _ = NativeMethods.SendMessage(handle, message, (nuint)first, packed);
                return true;
            }
        }
    }

    /// <summary>Changes the window's display scale, with a suggested rectangle half the time.</summary>
    /// <param name="window">The window.</param>
    /// <param name="first">Picks the new scale.</param>
    /// <param name="second">Picks whether a rectangle is suggested, and its size.</param>
    /// <returns><see langword="true"/> when the window has the new scale.</returns>
    private static bool Rescale(Win32Window window, int first, int second)
    {
        var dpi = LeastDpi + (first & DpiSpan);
        var rect = GCHandle.Alloc(new int[RectInts] { 0, 0, second, second }, GCHandleType.Pinned);
        try
        {
            var suggested = second % Halves == 0 ? 0 : rect.AddrOfPinnedObject();
            _ = NativeMethods.SendMessage((nint)window.WindowHandle, DpiChangedMessage, (nuint)(dpi | (dpi << 16)), suggested);
        }
        finally
        {
            rect.Free();
        }

        return Math.Abs(window.Scale - DisplayScale.FromDpi((uint)dpi)) < ScaleTolerance;
    }

    /// <summary>Drops files named from a text on the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text the names come from.</param>
    /// <param name="drops">The drops seen so far.</param>
    /// <returns><see langword="true"/> when the window reported the same names.</returns>
    private static bool DropFiles(Win32Window window, string text, List<string[]> drops)
    {
        string[] names = [.. text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(static name => Path.Combine(@"C:\dropped", name))];
        _ = NativeMethods.SendMessage((nint)window.WindowHandle, DropFilesMessage, (nuint)Win32WindowMessageTests.BuildDrop(names), 0);
        return drops.Count > 0 && drops[^1].AsSpan().SequenceEqual(names);
    }

    /// <summary>One thing done to the window.</summary>
    /// <param name="Call">What is done.</param>
    /// <param name="First">A number for it.</param>
    /// <param name="Second">Another number.</param>
    /// <param name="Text">A text for it.</param>
    /// <param name="Message">Which message is sent.</param>
    private sealed record Step(Call Call, int First, int Second, string Text, int Message);
}
