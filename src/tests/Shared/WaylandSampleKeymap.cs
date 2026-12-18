// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A small keyboard layout in the form compositors send, for tests of the Wayland keyboard.</summary>
internal static class WaylandSampleKeymap
{
    /// <summary>The kernel key code of the key at the first position of the top letter row, which types q.</summary>
    internal const uint QCode = 16;

    /// <summary>The kernel key code of the key that is z in the first group and a Cyrillic letter in the second.</summary>
    internal const uint ZCode = 21;

    /// <summary>The kernel key code of the first number pad key.</summary>
    internal const uint PadCode = 79;

    /// <summary>The kernel key code of a key with no symbols in the layout.</summary>
    internal const uint UnmappedCode = 100;

    /// <summary>Gets the layout text.</summary>
    internal static string Text { get; } = """
        xkb_keymap {
        xkb_keycodes "sample" {
            minimum = 8;
            maximum = 255;
            <AD01> = 24;
            <AD06> = 29;
            <KP1> = 87;
        };
        xkb_types "sample" {
            type "TWO_LEVEL" { modifiers= Shift; map[Shift]= Level2; };
        };
        xkb_symbols "sample" {
            name[group1]="German";
            key <AD01> { [ q, Q, at, Greek_OMEGA ] };
            key <AD06> { type= "ALPHABETIC", symbols[Group1]= [ z, Z ], symbols[Group2]= [ Cyrillic_en, Cyrillic_EN ] };
            key <KP1> { [ KP_End, KP_1 ] };
        };
        };
        """;
}
