// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a real window copies files and pictures to the Windows clipboard, places the text cursor and refuses an empty drag.</summary>
/// <remarks>The clipboard and a hidden window work without a signed in person, so these run on any Windows session.</remarks>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowDataExchangeTests
{
    /// <summary>One opaque pixel.</summary>
    private static readonly byte[] OnePixel = [1, 0, 0, byte.MaxValue];

    /// <summary>The paths copied.</summary>
    private static readonly string[] Paths = [@"C:\Temp\first.pdf", "C:\\Temp\\second \u00e9.pdf"];

    /// <summary>Verifies files copied are read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipboardFiles_RoundTrip()
    {
        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

        var files = ClipboardPatience.CopyAndRead(() => window.SetClipboardFiles(Paths) ? window.GetClipboardFiles() : null);

        await Assert.That(files).IsEquivalentTo(Paths);
        await Assert.That(window.SetClipboardFiles([])).IsFalse();
    }

    /// <summary>Verifies a picture copied is read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipboardImage_RoundTrip()
    {
        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        byte[] pixels = [1, 0, 0, byte.MaxValue, 0, 1, 0, byte.MaxValue];
        var image = new ClipboardImage(1 + 1, 1, pixels);

        var read = ClipboardPatience.CopyAndRead(
            () => window.SetClipboardImage(image, CancellationToken.None) ? window.GetClipboardImage(CancellationToken.None) : null);

        await Assert.That(read).IsNotNull();
        await Assert.That(read!.Rgba.ToArray()).IsEquivalentTo(pixels);
    }

    /// <summary>Verifies the bitmap form is read when there is no PNG.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipboardImage_ReadsABitmapAlone()
    {
        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var image = new ClipboardImage(1, 1, OnePixel);
        var handle = (nint)window.WindowHandle;
        var read = ClipboardPatience.CopyAndRead(
            () => Win32Clipboard.SetData(handle, [new(Win32Dib.Format, Win32Dib.FromImage(image))]) ? window.GetClipboardImage(CancellationToken.None) : null);

        await Assert.That(read?.Width).IsEqualTo(1);
    }

    /// <summary>Verifies placing the text cursor does nothing harmful, and a drag of no files is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_PlacesTheTextCursorAndRefusesAnEmptyDrag()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        window.SetTextInputArea(new(1, 1, 1, 1));

        await Assert.That(window.StartFileDrag([])).IsFalse();
    }
}
