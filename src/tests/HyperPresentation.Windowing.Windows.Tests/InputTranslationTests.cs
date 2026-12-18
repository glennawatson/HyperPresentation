// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that every platform layer turns its own key, button, modifier and wheel numbers into the same input.</summary>
public sealed class InputTranslationTests
{
    /// <summary>The Windows virtual key code of Page Down.</summary>
    private const uint Win32PageDown = 0x22;

    /// <summary>The Windows virtual key code of the plus key.</summary>
    private const uint Win32OemPlus = 0xBB;

    /// <summary>The Windows mouse key state of the left and middle buttons.</summary>
    private const nuint Win32LeftAndMiddle = 0x11;

    /// <summary>A code no platform layer maps.</summary>
    private const uint Unknown = 0x7FFF;

    /// <summary>Windows virtual keys and mouse key state become HyperPresentation keys and buttons.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowsKeysAndButtonsAreTranslated()
    {
        await Assert.That(Win32Input.ToKey('S')).IsEqualTo(Key.S);
        await Assert.That(Win32Input.ToKey(Win32PageDown)).IsEqualTo(Key.PageDown);
        await Assert.That(Win32Input.ToKey(Win32OemPlus)).IsEqualTo(Key.Plus);
        await Assert.That(Win32Input.ToKey(Unknown)).IsEqualTo(Key.Other);
        await Assert.That(Win32Input.ToHeldButtons(Win32LeftAndMiddle)).IsEqualTo(PointerButtons.Left | PointerButtons.Middle);
    }
}
