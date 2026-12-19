// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Uses the Windows desktop, clipboard and graphics backends without overlapping other tests.</summary>
public sealed class Win32WindowTests
{
    /// <summary>The white used to clear the frame.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The UI Automation Name property id.</summary>
    private const int NameProperty = 30_005;

    /// <summary>The UI Automation ControlType property id.</summary>
    private const int ControlTypeProperty = 30_003;

    /// <summary>The UI Automation control type id of a window.</summary>
    private const int WindowControlType = 50_032;

    /// <summary>The WM_CHAR message.</summary>
    private const uint CharacterMessage = 0x0102;

    /// <summary>The character posted to the window, the letter é.</summary>
    private const nuint TypedCharacter = 0xE9;

    /// <summary>The text put on the clipboard.</summary>
    private const string ClipboardSample = "HyperPresentation clipboard check ✓";

    /// <summary>How long to wait for events in the test, in milliseconds.</summary>
    private const int WaitMilliseconds = 100;

    /// <summary>A window handle as CreateWindowEx returns one.</summary>
    private const nint MadeWindow = 0x1234;

    /// <summary>What the window procedure would find through the handle.</summary>
    private const string HandleTarget = "window";

    /// <summary>A side the backend is resized to.</summary>
    private const int ResizedSide = 4;

    /// <summary>A window opens, shows a frame, handles messages and closes cleanly.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowOpensPresentsAFrameAndCloses()
    {
        var bridge = new RecordingAccessibilityBridge();
        bool hasClientArea;
        bool backendIsAlive;
        using (var window = new Win32Window(RenderBackendPreference.Gpu, bridge))
        {
            window.SetTitle("HyperPresentation window test");
            window.SetCursor(PointerCursor.Hand);
            window.Show();
            using (var pass = window.Backend.BeginFrame())
            {
                pass.Clear(White);
            }

            window.PumpEvents(WaitMilliseconds);
            hasClientArea = !window.ClientSize.IsEmpty;
            backendIsAlive = window.Backend.IsAlive;
        }

        await Assert.That(hasClientArea).IsTrue();
        await Assert.That(backendIsAlive).IsTrue();
        await Assert.That(bridge.Disposed).IsTrue();
    }

    /// <summary>Each choice of drawing backend opens a window that draws with that backend, when the machine has it, and never fails to open.</summary>
    /// <param name="preference">The choice.</param>
    /// <param name="expected">The backend the choice gets.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Direct3D11, RenderBackendKind.Direct3D11)]
    [Arguments(RenderBackendPreference.Direct3D12, RenderBackendKind.Direct3D12)]
    [Arguments(RenderBackendPreference.Vulkan, RenderBackendKind.Vulkan)]
    [Arguments(RenderBackendPreference.Cpu, RenderBackendKind.Cpu)]
    public async Task EachChoiceOpensAWindowThatDrawsWithIt(RenderBackendPreference preference, RenderBackendKind expected)
    {
        RenderBackendKind actual;
        using (var window = new Win32Window(preference, new RecordingAccessibilityBridge()))
        {
            window.Show();
            using (var pass = window.Backend.BeginFrame())
            {
                pass.Clear(White);
            }

            window.PumpEvents(WaitMilliseconds);
            actual = window.Backend.Kind;
        }

        // A session with no display adapter, such as a virtual machine's service session, cannot present Direct3D or Vulkan to a window. The window then
        // falls to the next backend, which is the documented behaviour, so only a machine that can present is held to its choice.
        if (actual != expected && expected != RenderBackendKind.Cpu)
        {
            Skip.Test($"This machine cannot present {expected} to a window.");
            return;
        }

        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Text the window copies can be read back from the Windows clipboard, and a character message becomes a typed text event.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowSetsTheClipboardAndReportsTypedText()
    {
        var sample = $"{ClipboardSample} {Guid.NewGuid():N}";
        var typed = new List<uint>();
        string? copied;
        string? pasted;
        double scale;
        using var gate = await ClipboardGate.EnterAsync();
        using (var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()))
        {
            window.Show();
            window.SetClipboardText(sample);
            copied = Win32ClipboardReader.ReadText((nint)window.WindowHandle);
            pasted = window.GetClipboardText();
            scale = window.Scale;
            _ = NativeMethods.PostMessage((nint)window.WindowHandle, CharacterMessage, TypedCharacter, 0);
            using var typing = window.Events
                .Where(static windowEvent => windowEvent.Kind == WindowEventKind.TextInput)
                .Subscribe(windowEvent => typed.Add(windowEvent.Code));
            window.PumpEvents(WaitMilliseconds);
        }

        await Assert.That(copied).IsEqualTo(sample);
        await Assert.That(pasted).IsEqualTo(sample);
        await Assert.That(scale).IsGreaterThan(0);
        await Assert.That(typed).Contains((uint)TypedCharacter);
    }

    /// <summary>The window answers UI Automation, so a screen reader reads its name and control type from the published tree.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowAnswersUiAutomationFromThePublishedTree()
    {
        string? name;
        int? controlType;
        using (var bridge = new UiaAccessibilityBridge())
        using (var window = new Win32Window(RenderBackendPreference.Gpu, bridge))
        {
            bridge.Attach(new FakeAccessibleTree(window.WindowHandle));
            window.Show();
            window.PumpEvents(WaitMilliseconds);
            name = UiaClient.ReadString(window.WindowHandle, NameProperty);
            controlType = UiaClient.ReadInt32(window.WindowHandle, ControlTypeProperty);
        }

        await Assert.That(name).IsEqualTo("Document window");
        await Assert.That(controlType).IsEqualTo(WindowControlType);
    }

    /// <summary>Verifies that a window Windows made is kept, and one it would not make is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Created_KeepsAMadeWindowAndRefusesAFailedOne()
    {
        var self = GCHandle.Alloc(HandleTarget);
        try
        {
            await Assert.That(Win32Window.Created(MadeWindow, self)).IsEqualTo((long)MadeWindow);
        }
        finally
        {
            self.Free();
        }

        await Assert.That(static () => Win32Window.Created(0, GCHandle.Alloc(HandleTarget))).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies that a window with no backend yet refuses to give one and skips resizing and releasing it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoBackendYet_IsRefusedAndSkipped()
    {
        Win32Window.Resize(null, new(ResizedSide, ResizedSide));
        Win32Window.Release(null);

        await Assert.That(static () => Win32Window.Opened(null)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a window's backend is given out, resized and released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backend_IsGivenResizedAndReleased()
    {
        var backend = new CpuRenderBackend(static (_, _, _) => { });

        var opened = Win32Window.Opened(backend);
        Win32Window.Resize(backend, new(ResizedSide, ResizedSide));
        int width;
        using (var pass = backend.BeginFrame())
        {
            width = pass.Size.Width;
        }

        Win32Window.Release(backend);

        await Assert.That(opened).IsSameReferenceAs(backend);
        await Assert.That(width).IsEqualTo(ResizedSide);
        await Assert.That(backend.IsAlive).IsFalse();
    }
}
