// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Any program may send a window a message. One whose numbers or addresses cannot be true does not fail the window.</summary>
public sealed class Win32ForeignMessageTests
{
    /// <summary>The WM_SIZE message.</summary>
    private const uint SizeMessage = 0x0005;

    /// <summary>The WM_NCCREATE message.</summary>
    private const uint NonClientCreateMessage = 0x0081;

    /// <summary>The WM_DPICHANGED message.</summary>
    private const uint DpiChangedMessage = 0x02E0;

    /// <summary>The dots per inch of a display at its normal scale.</summary>
    private const nuint Dpi = 96;

    /// <summary>The WM_DROPFILES message.</summary>
    private const uint DropFilesMessage = 0x0233;

    /// <summary>An address nothing is mapped at.</summary>
    private const nint NoMemory = 1;

    /// <summary>Verifies that a size no window can have is ignored.</summary>
    /// <param name="width">The width sent.</param>
    /// <param name="height">The height sent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(65_535, 65_535)]
    [Arguments(20_000, 10)]
    [Arguments(10, 20_000)]
    public async Task ImpossibleSize_IsIgnored(int width, int height)
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var before = window.ClientSize;

        _ = NativeMethods.SendMessage((nint)window.WindowHandle, SizeMessage, 0, (nint)(((uint)height << 16) | (uint)width));
        window.PumpEvents(0);

        await Assert.That(window.ClientSize).IsEqualTo(before);
    }

    /// <summary>Verifies that a drop of files whose memory does not exist reports no files.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DropOfNoMemory_IsIgnored()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        List<string[]> drops = [];
        using var subscription = window.FileDrops.Subscribe(drops.Add);

        _ = NativeMethods.SendMessage((nint)window.WindowHandle, DropFilesMessage, (nuint)NoMemory, 0);
        window.PumpEvents(0);

        await Assert.That(drops).IsEmpty();
    }

    /// <summary>Verifies that a drop block that names no files reports no path. The window fuzzer found an empty name reported under Wine.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DropOfNoFiles_NamesNoPath()
    {
        var paths = Win32Drops.Read(Win32WindowMessageTests.BuildDrop());

        await Assert.That(paths).IsEmpty();
    }

    /// <summary>Verifies that a creation or scale message with an address that cannot be read is ignored, and the window goes on working.</summary>
    /// <param name="message">The message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(NonClientCreateMessage)]
    [Arguments(DpiChangedMessage)]
    public async Task UnreadableAddress_IsIgnored(uint message)
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var before = window.ClientSize;

        _ = NativeMethods.SendMessage((nint)window.WindowHandle, message, Dpi, NoMemory);
        window.PumpEvents(0);

        await Assert.That(window.ClientSize).IsEqualTo(before);
    }
}
