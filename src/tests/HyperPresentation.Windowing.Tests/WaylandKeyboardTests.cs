// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Wayland keyboard state: the layout read from the compositor's file and the keys and characters it gives.</summary>
public sealed class WaylandKeyboardTests
{
    /// <summary>The wl_keyboard format for XKB text.</summary>
    private const uint XkbTextFormat = 1;

    /// <summary>A file size larger than the keyboard reads.</summary>
    private const uint HugeFile = 8 * 1024 * 1024;

    /// <summary>The kernel code of the A key.</summary>
    private const uint KeyA = 30;

    /// <summary>The second layout group.</summary>
    private const uint SecondGroup = 1;

    /// <summary>Verifies a descriptor that cannot be read leaves the keyboard on key positions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadKeymap_WithAnUnreadableFile_FallsBackToPositions()
    {
        SkipUnlessLinux();
        var keyboard = new WaylandKeyboard();

        // The write end of a pipe is a file that cannot be read, and the keyboard closes it as it does the compositor's file. A closed
        // descriptor would not do: another test's thread can be given the same number before the keyboard reads it.
        var descriptor = UnreadableFile.Create();

        keyboard.LoadKeymap(descriptor, XkbTextFormat, (uint)WaylandSampleKeymap.Text.Length);

        await Assert.That(keyboard.ToKey(KeyA)).IsEqualTo(Key.A);
        await Assert.That(keyboard.ToScalar(KeyA)).IsEqualTo((uint)'a');
    }

    /// <summary>Verifies a file that is too large, or in an unknown format, is closed and ignored.</summary>
    /// <param name="format">The format.</param>
    /// <param name="size">The size to claim.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, 100U)]
    [Arguments(1U, 0U)]
    [Arguments(1U, HugeFile)]
    public async Task LoadKeymap_WithAFileItWillNotRead_FallsBackToPositions(uint format, uint size)
    {
        SkipUnlessLinux();
        var keyboard = new WaylandKeyboard();

        keyboard.LoadKeymap(NewKeymapFile(WaylandSampleKeymap.Text), format, size);

        await Assert.That(keyboard.ToScalar(KeyA)).IsEqualTo((uint)'a');
    }

    /// <summary>Verifies a key of another script keeps the position of its key, so shortcuts still work, and a Latin letter is that letter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToKey_OnAnotherScript_KeepsThePosition()
    {
        SkipUnlessLinux();
        var keyboard = new WaylandKeyboard();
        keyboard.LoadKeymap(NewKeymapFile(WaylandSampleKeymap.Text), XkbTextFormat, (uint)Encoding.UTF8.GetByteCount(WaylandSampleKeymap.Text));

        var latin = keyboard.ToKey(WaylandSampleKeymap.ZCode);
        keyboard.SetModifiers(0, 0, 0, SecondGroup);
        var cyrillic = keyboard.ToKey(WaylandSampleKeymap.ZCode);

        await Assert.That(latin).IsEqualTo(Key.Z);
        await Assert.That(cyrillic).IsNotEqualTo(Key.Other);
    }

    /// <summary>Verifies that errors reading or naming a key map fall back to key positions, and other errors are not taken as such.</summary>
    /// <param name="kind">Which error.</param>
    /// <param name="expected">Whether it is a key map failure.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("io", true)]
    [Arguments("access", true)]
    [Arguments("unsupported", true)]
    [Arguments("library", true)]
    [Arguments("entry", true)]
    [Arguments("other", false)]
    public async Task IsMapFailure_KnowsTheErrorsOfAKeyMap(string kind, bool expected)
    {
        Exception error = kind switch
        {
            "io" => new IOException(),
            "access" => new UnauthorizedAccessException(),
            "unsupported" => new NotSupportedException(),
            "library" => new DllNotFoundException(),
            "entry" => new EntryPointNotFoundException(),
            _ => new InvalidOperationException(),
        };

        await Assert.That(WaylandKeyboard.IsMapFailure(error)).IsEqualTo(expected);
    }

    /// <summary>Makes a memory file that holds a layout.</summary>
    /// <param name="text">The layout text.</param>
    /// <returns>The descriptor, which the keyboard closes.</returns>
    private static int NewKeymapFile(string text)
    {
        var descriptor = WaylandNative.MemfdCreate("hyperpresentation-keymap", 0);
        File.WriteAllBytes($"/proc/self/fd/{descriptor}", Encoding.UTF8.GetBytes(text));
        return descriptor;
    }

    /// <summary>Skips a test where the keyboard's file handling and libX11 do not exist.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The Wayland keyboard is on Linux.");
        }
    }
}
