// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that every platform layer turns its own key, button, modifier and wheel numbers into the same input.</summary>
public sealed class InputTranslationTests
{
    /// <summary>The X11 key symbol of Page Down.</summary>
    private const uint X11PageDown = 0xFF56;

    /// <summary>The X11 key symbol of an upper case C.</summary>
    private const uint X11UpperC = 0x43;

    /// <summary>The X11 key symbol of the euro sign, which is its Unicode value with the Unicode symbol mark.</summary>
    private const uint X11EuroSign = 0x010020AC;

    /// <summary>The evdev code of the Q key.</summary>
    private const uint EvdevLetterQ = 16;

    /// <summary>The evdev code of the F key.</summary>
    private const uint EvdevLetterF = 33;

    /// <summary>The evdev code of the slash key.</summary>
    private const uint EvdevSlash = 53;

    /// <summary>The X11 state of Control with Shift and the left button.</summary>
    private const uint X11ControlShiftLeft = 0x105;

    /// <summary>The X11 button the wheel reports when it turns down.</summary>
    private const uint X11WheelDown = 5;

    /// <summary>The Linux input code of Page Down.</summary>
    private const uint EvdevPageDown = 109;

    /// <summary>The Linux input code of the right pointer button.</summary>
    private const uint EvdevRightButton = 0x111;

    /// <summary>The axis amount a compositor reports for one wheel notch down.</summary>
    private const double WaylandNotchDown = 15;

    /// <summary>The Windows virtual key code of Page Down.</summary>
    private const uint Win32PageDown = 0x22;

    /// <summary>The Windows virtual key code of the plus key.</summary>
    private const uint Win32OemPlus = 0xBB;

    /// <summary>The Windows mouse key state of the left and middle buttons.</summary>
    private const nuint Win32LeftAndMiddle = 0x11;

    /// <summary>A code no platform layer maps.</summary>
    private const uint Unknown = 0x7FFF;

    /// <summary>X11 and Wayland agree on a navigation key, and a key the app has no use for is reported as other.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LinuxHeadsFindNavigationKeys()
    {
        await Assert.That(X11Input.ToKey(X11PageDown)).IsEqualTo(Key.PageDown);
        await Assert.That(EvdevInput.ToKey(EvdevPageDown)).IsEqualTo(Key.PageDown);
        await Assert.That(X11Input.ToKey(Unknown)).IsEqualTo(Key.Other);
        await Assert.That(EvdevInput.ToKey(Unknown)).IsEqualTo(Key.Other);
    }

    /// <summary>Letters are found in either case on X11.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task X11LettersAreFoundInEitherCase() => await Assert.That(X11Input.ToKey(X11UpperC)).IsEqualTo(Key.C);

    /// <summary>Keys that type become characters: Latin-1 and Unicode key symbols on X11, and key positions on Wayland, with and without Shift.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TypingKeysBecomeCharacters()
    {
        await Assert.That(X11Input.ToScalar(X11UpperC)).IsEqualTo((uint)'C');
        await Assert.That(X11Input.ToScalar(X11EuroSign)).IsEqualTo((uint)'€');
        await Assert.That(X11Input.ToScalar(X11PageDown)).IsEqualTo(0U);
        await Assert.That(EvdevInput.ToScalar(EvdevLetterQ, false)).IsEqualTo((uint)'q');
        await Assert.That(EvdevInput.ToScalar(EvdevLetterQ, true)).IsEqualTo((uint)'Q');
        await Assert.That(EvdevInput.ToScalar(EvdevSlash, true)).IsEqualTo((uint)'?');
        await Assert.That(EvdevInput.ToScalar(EvdevPageDown, false)).IsEqualTo(0U);
    }

    /// <summary>The letters of the window shortcuts are found on every system.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ShortcutLettersAreFound()
    {
        await Assert.That(X11Input.ToKey('o')).IsEqualTo(Key.O);
        await Assert.That(X11Input.ToKey('W')).IsEqualTo(Key.W);
        await Assert.That(EvdevInput.ToKey(EvdevLetterF)).IsEqualTo(Key.F);
        if (OperatingSystem.IsWindows())
        {
            await Assert.That(Win32Input.ToKey('S')).IsEqualTo(Key.S);
        }
    }

    /// <summary>X11 state bits become the modifiers and the buttons held.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task X11StateSplitsIntoModifiersAndButtons()
    {
        await Assert.That(X11Input.ToModifiers(X11ControlShiftLeft)).IsEqualTo(KeyModifiers.Control | KeyModifiers.Shift);
        await Assert.That(X11Input.ToHeldButtons(X11ControlShiftLeft)).IsEqualTo(PointerButtons.Left);
    }

    /// <summary>A Wayland button code becomes an app button.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WaylandButtonsAreTranslated() => await Assert.That(EvdevInput.ToButton(EvdevRightButton)).IsEqualTo(PointerButtons.Right);

    /// <summary>A wheel notch down is one negative notch on X11 and Wayland.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WheelDownIsANegativeNotch()
    {
        await Assert.That(X11Input.ToWheel(X11WheelDown).Upward).IsEqualTo(-WindowEvent.ScrollNotch);
        await Assert.That(EvdevInput.ToScroll(WaylandNotchDown)).IsEqualTo(-WindowEvent.ScrollNotch);
    }

    /// <summary>Windows virtual keys and mouse key state become HyperPresentation keys and buttons.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task WindowsKeysAndButtonsAreTranslated()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Windows platform layer only runs on Windows.");
            return;
        }

        await Assert.That(Win32Input.ToKey(Win32PageDown)).IsEqualTo(Key.PageDown);
        await Assert.That(Win32Input.ToKey(Win32OemPlus)).IsEqualTo(Key.Plus);
        await Assert.That(Win32Input.ToKey(Unknown)).IsEqualTo(Key.Other);
        await Assert.That(Win32Input.ToHeldButtons(Win32LeftAndMiddle)).IsEqualTo(PointerButtons.Left | PointerButtons.Middle);
    }
}
