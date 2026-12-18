// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Turns Windows virtual key codes and mouse key state into the app's own input types.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Input
{
    /// <summary>The mouse key state bit of the left button.</summary>
    private const nuint LeftHeld = 0x01;

    /// <summary>The mouse key state bit of the right button.</summary>
    private const nuint RightHeld = 0x02;

    /// <summary>The mouse key state bit of the middle button.</summary>
    private const nuint MiddleHeld = 0x10;

    /// <summary>The app key of each code the app has a use for: navigation and editing keys, the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> AppKeys = KeyCodes.Read(
        """
        Left=25 Right=27 Up=26 Down=28 PageUp=21 PageDown=22 Home=24 End=23
        Enter=0D Escape=1B Delete=2E Back=08 Tab=09 Space=20 F2=71 Plus=BB
        Plus=6B Minus=BD Minus=6D A=41 C=43 F=46 O=4F S=53
        W=57 V=56 X=58 B=42 D=44 E=45 G=47 H=48
        M=4D F5=74 F11=7A I=49 N=4E P=50 T=54 Y=59
        Z=5A Comma=BC Period=BE Digit0=30 Digit1=31 Digit2=32 Digit4=34 F3=72
        F4=73 F6=75 F7=76 F9=78 F10=79 Menu=5D J=4A K=4B
        L=4C Q=51 R=52 U=55 Digit3=33 Digit5=35 Digit6=36 Digit7=37
        Digit8=38 Digit9=39 F1=70 F8=77 F12=7B Insert=2D
        """);

    /// <summary>Finds the app key of a virtual key code.</summary>
    /// <param name="virtualKey">The virtual key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Key ToKey(uint virtualKey) => AppKeys.GetValueOrDefault(virtualKey);

    /// <summary>Turns the mouse key state of a mouse message into the buttons held.</summary>
    /// <param name="keyState">The first parameter of the message.</param>
    /// <returns>The buttons.</returns>
    public static PointerButtons ToHeldButtons(nuint keyState) =>
        ((keyState & LeftHeld) != 0 ? PointerButtons.Left : PointerButtons.None)
        | ((keyState & MiddleHeld) != 0 ? PointerButtons.Middle : PointerButtons.None)
        | ((keyState & RightHeld) != 0 ? PointerButtons.Right : PointerButtons.None);
}
