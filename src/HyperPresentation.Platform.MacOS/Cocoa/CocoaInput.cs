// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Turns macOS virtual key codes and modifier flags into the app's own input types. The key codes name key positions, so the
/// letter and sign keys are found where a US layout has them; the navigation keys are the same on every layout.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaInput
{
    /// <summary>The modifier flag of Shift.</summary>
    private const ulong ShiftFlag = 1 << 17;

    /// <summary>The modifier flag of Control.</summary>
    private const ulong ControlFlag = 1 << 18;

    /// <summary>The modifier flag of Option.</summary>
    private const ulong OptionFlag = 1 << 19;

    /// <summary>The modifier flag of Command.</summary>
    private const ulong CommandFlag = 1 << 20;

    /// <summary>The app key of each code the app has a use for: navigation and editing keys, the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> AppKeys = KeyCodes.Read(
        """
        Left=7B Right=7C Up=7E Down=7D PageUp=74 PageDown=79 Home=73 End=77
        Enter=24 Enter=4C Escape=35 Delete=75 Back=33 Tab=30 Space=31 F2=78
        Plus=18 Plus=45 Minus=1B Minus=4E A=00 C=08 F=03 O=1F
        S=01 W=0D V=09 X=07 B=0B D=02 E=0E G=05
        H=04 M=2E F5=60 F11=67 I=22 N=2D P=23 T=11
        Y=10 Z=06 Comma=2B Period=2F Digit0=1D Digit1=12 Digit2=13 Digit4=15
        F3=63 F4=76 F6=61 F7=62 F9=65 F10=6D J=26 K=28
        L=25 Q=0C R=0F U=20 Digit3=14 Digit5=17 Digit6=16 Digit7=1A
        Digit8=1C Digit9=19 F1=7A F8=64 F12=6F Insert=72
        """);

    /// <summary>The app key of each ASCII letter and digit a key gives on the layout in use, by the character's code.</summary>
    private static readonly Dictionary<uint, Key> CharacterKeys = KeyCodes.Read(
        """
        A=61 B=62 C=63 D=64 E=65 F=66 G=67 H=68 I=69 J=6A K=6B L=6C M=6D
        N=6E O=6F P=70 Q=71 R=72 S=73 T=74 U=75 V=76 W=77 X=78 Y=79 Z=7A
        Digit0=30 Digit1=31 Digit2=32 Digit3=33 Digit4=34 Digit5=35 Digit6=36 Digit7=37 Digit8=38 Digit9=39
        """);

    /// <summary>
    /// Finds the app key of a key from the character it makes on the layout in use when it is a letter or a digit, so Command and A
    /// is the key marked A on an AZERTY keyboard, where a key code would name another key. Any other key is found by its code.
    /// </summary>
    /// <param name="keyCode">The key code.</param>
    /// <param name="charactersIgnoringModifiers">What <c>charactersIgnoringModifiers</c> gave for the event.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    public static Key ToKey(ushort keyCode, string? charactersIgnoringModifiers) =>
        charactersIgnoringModifiers is { Length: 1 } text && CharacterKeys.TryGetValue(char.ToLowerInvariant(text[0]), out var key) ? key : ToKey(keyCode);

    /// <summary>Finds the app key of a key code.</summary>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Key ToKey(ushort keyCode) => AppKeys.GetValueOrDefault(keyCode);

    /// <summary>Tells whether the Command key is held, which makes a key press a key equivalent the menu bar may take.</summary>
    /// <param name="flags">The modifier flags of an event.</param>
    /// <returns><see langword="true"/> when Command is held.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsCommandChord(ulong flags) => (flags & CommandFlag) != 0;

    /// <summary>
    /// Turns modifier flags into the modifier keys held. Command does on a Mac what Control does elsewhere, such as copying and
    /// zooming, so Command is reported as Control and the Mac's own Control key as Meta.
    /// </summary>
    /// <param name="flags">The modifier flags of an event.</param>
    /// <returns>The modifiers.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static KeyModifiers ToModifiers(ulong flags) => new ModifierMasks(ShiftFlag, CommandFlag, OptionFlag, ControlFlag).Read(flags);
}
