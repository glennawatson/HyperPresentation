// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Holds modifier keys down in the thread's key state table and checks the modifier bits the platform reads. It runs only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32CursorsModifiersTests
{
    /// <summary>The number of keys in the key state table.</summary>
    private const int TableSize = 256;

    /// <summary>The bit that says a key is down.</summary>
    private const byte Down = 0x80;

    /// <summary>The virtual key of Shift.</summary>
    private const int ShiftKey = 0x10;

    /// <summary>The virtual key of Control.</summary>
    private const int ControlKey = 0x11;

    /// <summary>The virtual key of Alt.</summary>
    private const int AltKey = 0x12;

    /// <summary>Verifies that no modifier is reported while none is down, and each is reported while it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Modifiers_ReportTheKeysDown()
    {
        var none = ModifiersWith(false);
        var all = ModifiersWith(true);

        await Assert.That(none).IsEqualTo(KeyModifiers.None);
        await Assert.That(all).IsEqualTo(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt);
    }

    /// <summary>Reads the modifiers while the three modifier keys are all down or all up, and puts the key states back.</summary>
    /// <param name="down">Whether the keys are down.</param>
    /// <returns>The modifiers.</returns>
    private static unsafe KeyModifiers ModifiersWith(bool down)
    {
        byte* saved = stackalloc byte[TableSize];
        byte* edited = stackalloc byte[TableSize];
        _ = NativeMethods.GetKeyboardState(saved);
        new ReadOnlySpan<byte>(saved, TableSize).CopyTo(new(edited, TableSize));
        var state = down ? Down : (byte)0;
        edited[ShiftKey] = state;
        edited[ControlKey] = state;
        edited[AltKey] = state;
        _ = NativeMethods.SetKeyboardState(edited);
        try
        {
            return Win32Cursors.Modifiers();
        }
        finally
        {
            _ = NativeMethods.SetKeyboardState(saved);
        }
    }
}
