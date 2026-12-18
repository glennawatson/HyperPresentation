// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of the Windows members that work on window, drop and clipboard handles.</summary>
public sealed class Win32HandlesFuzzTests
{
    /// <summary>The smallest client side asked for, which is wider than any window frame needs.</summary>
    private const int SmallestSide = 200;

    /// <summary>The largest client side asked for, which every desktop has room for.</summary>
    private const int LargestSide = 600;

    /// <summary>The most bytes a clipboard block is rounded up by.</summary>
    private const int Rounding = 16;

    /// <summary>The clipboard format of text.</summary>
    private const uint UnicodeText = 13;

    /// <summary>The most characters of generated text.</summary>
    private const int Longest = 64;

    /// <summary>The number that means no handle.</summary>
    private const long NoHandle = 0;

    /// <summary>A number in the part of memory no program can use.</summary>
    private const long UnusedAddress = 0x10000;

    /// <summary>Verifies a drop block gives back the paths it was built from, and a number that is no block gives none.</summary>
    [Test]
    public void Drops_ReadABlock_AndRefuseAnyOtherNumber() =>
        ReadDrops();

    /// <summary>Verifies a client area takes the size asked for, comes back from full screen unchanged, and a number that is no window is harmless.</summary>
    [Test]
    public void Window_TakesItsSize_AndComesBackFromFullScreen() =>
        ResizeAndFill();

    /// <summary>Verifies bytes put on the clipboard come back, whatever they are, and text with no end is read no further than its block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_GivesBackWhatItWasGiven()
    {
        using var gate = await ClipboardGate.EnterAsync();
        CopyAndPaste();
    }

    /// <summary>Verifies an empty drag is refused.</summary>
    [Test]
    public void FileDrag_OfNothing_IsRefused() =>
        RefuseEmptyDrags();

    /// <summary>Reads real drop blocks and numbers that are none.</summary>
    [SupportedOSPlatform("windows")]
    private static void ReadDrops()
    {
        Gen.String[Gen.Char['a', 'z'], 1, Longest].Array[1, 4].Sample(
            static paths =>
            {
                var block = Win32GlobalMemory.Copy(Win32DropFiles.Build(paths));
                var position = Win32Drops.ReadPosition(block);
                return position == default && Win32Drops.Read(block).AsSpan().SequenceEqual(paths);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        Gen.OneOf(NoHandle, 1L, -1L, UnusedAddress).Sample(
            static number => Win32Drops.Read((nint)number).Length == 0 && Win32Drops.ReadPosition((nint)number) == default,
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Sizes a window and fills the screen with it.</summary>
    [SupportedOSPlatform("windows")]
    private static void ResizeAndFill()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        Gen.Select(Gen.Int[SmallestSide, LargestSide], Gen.Int[SmallestSide, LargestSide], static (width, height) => new SurfaceSize(width, height))
            .Sample(
                size =>
                {
                    Win32WindowSize.SetClient(handle, size.Width, size.Height);
                    window.PumpEvents(0);
                    var sized = window.ClientSize;
                    var before = Win32FullScreen.Enter(handle);
                    window.PumpEvents(0);
                    Win32FullScreen.Leave(handle, before);
                    window.PumpEvents(0);

                    // Numbers that name no window change nothing.
                    Win32WindowSize.SetClient(1, size.Width, size.Height);
                    Win32FullScreen.Leave(1, before);
                    return sized == size && window.ClientSize == size && before is { Width: > 0, Height: > 0 };
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Copies bytes and text to the clipboard and reads them back.</summary>
    [SupportedOSPlatform("windows")]
    private static void CopyAndPaste()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        var format = Win32Clipboard.Registered("HyperPresentation fuzz bytes");
        Gen.Byte.Array[1, Longest].Sample(
            bytes => ClipboardPatience.CopyAndRead(
                    () => Win32Clipboard.SetData(handle, [new Win32ClipboardItem(format, bytes)]) ? Win32Clipboard.GetData(handle, format) : null) is { } read
                && read.AsSpan().StartsWith(bytes),
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        Gen.Int[1, Longest].Sample(
            characters =>
            {
                var unended = new byte[characters * sizeof(char)];
                for (var at = 0; at < unended.Length; at += sizeof(char))
                {
                    unended[at] = (byte)'A';
                }

                // Windows may write the terminator over the last character, so only what comes before it is certain.
                return ClipboardPatience.CopyAndRead(() => Win32Clipboard.SetData(handle, [new(UnicodeText, unended)]) ? Win32Clipboard.GetText(handle) : null) is { } text
                    && text.Length <= characters + (Rounding / sizeof(char))
                    && !text.AsSpan().ContainsAnyExcept('A');
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        var native = Win32ClipboardMemory.Native();
        Gen.Select(Gen.Bool, FuzzValues.Text, static (allocates, text) => new Failing(allocates, text ?? string.Empty)).Sample(
            failing => !Win32Clipboard.SetText(handle, failing.Text, new(failing.Allocates ? native.Alloc : static (_, _) => 0, static _ => 0)),
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Starts drags of nothing.</summary>
    [SupportedOSPlatform("windows")]
    private static void RefuseEmptyDrags() =>
        Gen.Bool.Sample(
            static missing =>
            {
                if (!missing)
                {
                    return !Win32FileDrag.Start([]);
                }

                try
                {
                    _ = Win32FileDrag.Start(null!);
                    return false;
                }
                catch (ArgumentNullException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Clipboard memory that fails.</summary>
    /// <param name="Allocates">Whether the memory is made but cannot be locked.</param>
    /// <param name="Text">The text to copy.</param>
    private sealed record Failing(bool Allocates, string Text);
}
