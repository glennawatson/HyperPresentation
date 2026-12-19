// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Turns X11 key symbols, button numbers and state bits into the app's own input types.</summary>
public static class X11Input
{
    /// <summary>The key symbol of Home.</summary>
    private const uint HomeSymbol = 0xFF50;

    /// <summary>The key symbol of the left arrow.</summary>
    private const uint LeftSymbol = 0xFF51;

    /// <summary>The key symbol of the up arrow.</summary>
    private const uint UpSymbol = 0xFF52;

    /// <summary>The key symbol of the right arrow.</summary>
    private const uint RightSymbol = 0xFF53;

    /// <summary>The key symbol of the down arrow.</summary>
    private const uint DownSymbol = 0xFF54;

    /// <summary>The key symbol of Page Up.</summary>
    private const uint PageUpSymbol = 0xFF55;

    /// <summary>The key symbol of Page Down.</summary>
    private const uint PageDownSymbol = 0xFF56;

    /// <summary>The key symbol of End.</summary>
    private const uint EndSymbol = 0xFF57;

    /// <summary>The key symbol of Return.</summary>
    private const uint ReturnSymbol = 0xFF0D;

    /// <summary>The key symbol of Enter on the number pad.</summary>
    private const uint PadEnterSymbol = 0xFF8D;

    /// <summary>The key symbol of Escape.</summary>
    private const uint EscapeSymbol = 0xFF1B;

    /// <summary>The key symbol of Delete.</summary>
    private const uint DeleteSymbol = 0xFFFF;

    /// <summary>The key symbol of Backspace.</summary>
    private const uint BackspaceSymbol = 0xFF08;

    /// <summary>The key symbol of Tab.</summary>
    private const uint TabSymbol = 0xFF09;

    /// <summary>The key symbol Shift and Tab make together.</summary>
    private const uint BackTabSymbol = 0xFE20;

    /// <summary>The key symbol of the space bar.</summary>
    private const uint SpaceSymbol = 0x20;

    /// <summary>The key symbol of the plus sign.</summary>
    private const uint PlusSymbol = 0x2B;

    /// <summary>The key symbol of the equals sign, which is the plus key without Shift.</summary>
    private const uint EqualsSymbol = 0x3D;

    /// <summary>The key symbol of plus on the number pad.</summary>
    private const uint PadAddSymbol = 0xFFAB;

    /// <summary>The key symbol of the minus sign.</summary>
    private const uint MinusSymbol = 0x2D;

    /// <summary>The key symbol of minus on the number pad.</summary>
    private const uint PadSubtractSymbol = 0xFFAD;

    /// <summary>The key symbol of the letter a, the first of the letters in order.</summary>
    private const uint FirstLetterSymbol = 0x61;

    /// <summary>The key symbol of the digit 0, the first of the digits in order.</summary>
    private const uint FirstDigitSymbol = 0x30;

    /// <summary>The key symbol of F1, the first of the function keys in order.</summary>
    private const uint FirstFunctionKeySymbol = 0xFFBE;

    /// <summary>The key symbol of the comma.</summary>
    private const uint CommaSymbol = 0x2C;

    /// <summary>The key symbol of the full stop.</summary>
    private const uint PeriodSymbol = 0x2E;

    /// <summary>The key symbol of the menu key.</summary>
    private const uint MenuSymbol = 0xFF67;

    /// <summary>The key symbol of Insert.</summary>
    private const uint InsertSymbol = 0xFF63;

    /// <summary>The key symbol of Insert on the number pad.</summary>
    private const uint PadInsertSymbol = 0xFF9E;

    /// <summary>The key symbol of the left Shift key.</summary>
    private const uint LeftShiftSymbol = 0xFFE1;

    /// <summary>The key symbol of the right Shift key.</summary>
    private const uint RightShiftSymbol = 0xFFE2;

    /// <summary>The key symbol of the left Control key.</summary>
    private const uint LeftControlSymbol = 0xFFE3;

    /// <summary>The key symbol of the right Control key.</summary>
    private const uint RightControlSymbol = 0xFFE4;

    /// <summary>The key symbol of the left Alt key.</summary>
    private const uint LeftAltSymbol = 0xFFE9;

    /// <summary>The key symbol of the right Alt key, on layouts where it is not AltGr.</summary>
    private const uint RightAltSymbol = 0xFFEA;

    /// <summary>The key symbol of the left logo key.</summary>
    private const uint LeftSuperSymbol = 0xFFEB;

    /// <summary>The key symbol of the right logo key.</summary>
    private const uint RightSuperSymbol = 0xFFEC;

    /// <summary>The first key symbol that is a printing Latin-1 character and its own Unicode value.</summary>
    private const uint FirstPrinting = 0x20;

    /// <summary>The last printing ASCII key symbol.</summary>
    private const uint LastAscii = 0x7E;

    /// <summary>The first printing key symbol of the upper half of Latin-1.</summary>
    private const uint FirstUpperLatin = 0xA0;

    /// <summary>The last key symbol of Latin-1.</summary>
    private const uint LastLatin = 0xFF;

    /// <summary>The value added to a Unicode scalar to make its key symbol.</summary>
    private const uint UnicodeSymbolBase = 0x01000000;

    /// <summary>The largest Unicode key symbol.</summary>
    private const uint LastUnicodeSymbol = 0x0110FFFF;

    /// <summary>The first key symbol of the older sets for scripts outside Latin-1.</summary>
    private const uint FirstScriptSymbol = 0x100;

    /// <summary>The first key symbol of the keys that type nothing, such as the arrows and the modifiers.</summary>
    private const uint FirstFunctionSymbol = 0xFD00;

    /// <summary>The bit that turns an upper case Latin letter symbol into its lower case symbol.</summary>
    private const uint LowerCaseBit = 0x20;

    /// <summary>The first upper case Latin letter symbol.</summary>
    private const uint FirstUpperCase = 0x41;

    /// <summary>The last upper case Latin letter symbol.</summary>
    private const uint LastUpperCase = 0x5A;

    /// <summary>The state bit of Shift.</summary>
    private const uint ShiftState = 1;

    /// <summary>The state bit of Control.</summary>
    private const uint ControlState = 1 << 2;

    /// <summary>The state bit of Alt, which X11 calls Mod1.</summary>
    private const uint AltState = 1 << 3;

    /// <summary>The state bit of the Meta or logo key, which X11 calls Mod4.</summary>
    private const uint MetaState = 1 << 6;

    /// <summary>The state bit of the left button.</summary>
    private const uint LeftButtonState = 1 << 8;

    /// <summary>The state bit of the middle button.</summary>
    private const uint MiddleButtonState = 1 << 9;

    /// <summary>The state bit of the right button.</summary>
    private const uint RightButtonState = 1 << 10;

    /// <summary>The button number of the left button.</summary>
    private const uint LeftButton = 1;

    /// <summary>The button number of the middle button.</summary>
    private const uint MiddleButton = 2;

    /// <summary>The button number of the right button.</summary>
    private const uint RightButton = 3;

    /// <summary>The button number the wheel reports when it turns up.</summary>
    private const uint WheelUp = 4;

    /// <summary>The button number the wheel reports when it turns down.</summary>
    private const uint WheelDown = 5;

    /// <summary>The button number the wheel reports when it tilts left.</summary>
    private const uint WheelLeft = 6;

    /// <summary>The button number the wheel reports when it tilts right.</summary>
    private const uint WheelRight = 7;

    /// <summary>The app key of each code the app has a use for: navigation and editing keys, the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> AppKeys = BuildAppKeys();

    /// <summary>Finds the app key of a key symbol.</summary>
    /// <param name="symbol">The key symbol.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    public static Key ToKey(uint symbol)
    {
        var lower = symbol is >= FirstUpperCase and <= LastUpperCase ? symbol | LowerCaseBit : symbol;
        return AppKeys.GetValueOrDefault(lower);
    }

    /// <summary>Finds the character a key symbol types, in any script.</summary>
    /// <param name="symbol">The key symbol with Shift applied.</param>
    /// <returns>The Unicode scalar value, or 0 when the symbol types nothing the app can use.</returns>
    public static uint ToScalar(uint symbol) => symbol switch
    {
        (>= FirstPrinting and <= LastAscii) or (>= FirstUpperLatin and <= LastLatin) => symbol,
        > UnicodeSymbolBase and <= LastUnicodeSymbol => symbol - UnicodeSymbolBase,
        >= FirstScriptSymbol and < FirstFunctionSymbol => ToScriptScalar(symbol),
        _ => 0,
    };

    /// <summary>Turns X11 state bits into the modifier keys held.</summary>
    /// <param name="state">The state bits of an input event.</param>
    /// <returns>The modifiers.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static KeyModifiers ToModifiers(uint state) => new ModifierMasks(ShiftState, ControlState, AltState, MetaState).Read(state);

    /// <summary>
    /// Gets the modifiers held once a key event has happened. X11 and Wayland report the modifiers from before a key, so the press of a
    /// modifier itself does not show it; Windows and macOS report them from after, which is what an app expects of every event.
    /// </summary>
    /// <param name="symbol">The key's symbol.</param>
    /// <param name="held">The modifiers held before the event.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <returns>The modifiers held after it.</returns>
    public static KeyModifiers HeldAfter(uint symbol, KeyModifiers held, bool pressed)
    {
        var own = symbol switch
        {
            LeftShiftSymbol or RightShiftSymbol => KeyModifiers.Shift,
            LeftControlSymbol or RightControlSymbol => KeyModifiers.Control,
            LeftAltSymbol or RightAltSymbol => KeyModifiers.Alt,
            LeftSuperSymbol or RightSuperSymbol => KeyModifiers.Meta,
            _ => KeyModifiers.None,
        };
        return pressed ? held | own : held & ~own;
    }

    /// <summary>Turns X11 state bits into the pointer buttons held.</summary>
    /// <param name="state">The state bits of an input event.</param>
    /// <returns>The buttons.</returns>
    public static PointerButtons ToHeldButtons(uint state) =>
        ((state & LeftButtonState) != 0 ? PointerButtons.Left : PointerButtons.None)
        | ((state & MiddleButtonState) != 0 ? PointerButtons.Middle : PointerButtons.None)
        | ((state & RightButtonState) != 0 ? PointerButtons.Right : PointerButtons.None);

    /// <summary>Turns an X11 button number into a pointer button.</summary>
    /// <param name="button">The button number.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for a wheel or extra button.</returns>
    public static PointerButtons ToButton(uint button) => button switch
    {
        LeftButton => PointerButtons.Left,
        MiddleButton => PointerButtons.Middle,
        RightButton => PointerButtons.Right,
        _ => PointerButtons.None,
    };

    /// <summary>Finds the scroll a wheel button stands for.</summary>
    /// <param name="button">The button number.</param>
    /// <returns>The scroll in notch units, sideways and then up and down, or the default when the button is not a wheel.</returns>
    public static WheelStep ToWheel(uint button) => button switch
    {
        WheelUp => new(0, Windowing.Windows.WindowEvent.ScrollNotch),
        WheelDown => new(0, -Windowing.Windows.WindowEvent.ScrollNotch),
        WheelLeft => new(Windowing.Windows.WindowEvent.ScrollNotch, 0),
        WheelRight => new(-Windowing.Windows.WindowEvent.ScrollNotch, 0),
        _ => default,
    };

    /// <summary>Finds the character an older key symbol of a script outside Latin-1 types.</summary>
    /// <param name="symbol">The key symbol.</param>
    /// <returns>The Unicode scalar value, or 0 when the symbol types nothing.</returns>
    private static uint ToScriptScalar(uint symbol)
    {
        // The older symbols of Greek, Cyrillic, Hebrew, Arabic, Thai and the wider Latin sets are looked up in the table.
        var scalar = KeysymTables.Character(symbol);
        return scalar >= FirstPrinting ? scalar : 0;
    }

    /// <summary>Builds the table of app keys.</summary>
    /// <returns>The app key of each key symbol the app has a use for.</returns>
    private static Dictionary<uint, Key> BuildAppKeys()
    {
        var keys = new Dictionary<uint, Key>
        {
            [LeftSymbol] = Key.Left,
            [RightSymbol] = Key.Right,
            [UpSymbol] = Key.Up,
            [DownSymbol] = Key.Down,
            [PageUpSymbol] = Key.PageUp,
            [PageDownSymbol] = Key.PageDown,
            [HomeSymbol] = Key.Home,
            [EndSymbol] = Key.End,
            [ReturnSymbol] = Key.Enter,
            [PadEnterSymbol] = Key.Enter,
            [EscapeSymbol] = Key.Escape,
            [DeleteSymbol] = Key.Delete,
            [BackspaceSymbol] = Key.Back,
            [TabSymbol] = Key.Tab,
            [BackTabSymbol] = Key.Tab,
            [SpaceSymbol] = Key.Space,
            [PlusSymbol] = Key.Plus,
            [EqualsSymbol] = Key.Plus,
            [PadAddSymbol] = Key.Plus,
            [MinusSymbol] = Key.Minus,
            [PadSubtractSymbol] = Key.Minus,
            [CommaSymbol] = Key.Comma,
            [PeriodSymbol] = Key.Period,
            [MenuSymbol] = Key.Menu,
            [InsertSymbol] = Key.Insert,
            [PadInsertSymbol] = Key.Insert,
        };

        // Each of these runs of key symbols is unbroken, so only the keys are listed, in the order of the symbols.
        AddRun(
            keys,
            FirstLetterSymbol,
            [
                Key.A, Key.B, Key.C, Key.D, Key.E, Key.F, Key.G, Key.H, Key.I, Key.J, Key.K, Key.L, Key.M,
                Key.N, Key.O, Key.P, Key.Q, Key.R, Key.S, Key.T, Key.U, Key.V, Key.W, Key.X, Key.Y, Key.Z,
            ]);
        AddRun(
            keys,
            FirstDigitSymbol,
            [Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9]);
        AddRun(
            keys,
            FirstFunctionKeySymbol,
            [Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11, Key.F12]);
        return keys;
    }

    /// <summary>Adds keys whose symbols follow one another.</summary>
    /// <param name="keys">The table.</param>
    /// <param name="first">The symbol of the first key.</param>
    /// <param name="run">The keys, in the order of their symbols.</param>
    private static void AddRun(Dictionary<uint, Key> keys, uint first, ReadOnlySpan<Key> run)
    {
        for (var i = 0; i < run.Length; i++)
        {
            keys.Add(first + (uint)i, run[i]);
        }
    }
}
