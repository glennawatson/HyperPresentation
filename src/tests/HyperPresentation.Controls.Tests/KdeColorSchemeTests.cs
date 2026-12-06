// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that KDE colour scheme files are read as Plasma writes them.</summary>
public sealed class KdeColorSchemeTests
{
    /// <summary>Verifies that decimal channels are read into the named role of the named set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_DecimalChannels_SetTheRole()
    {
        var palette = KdeColorScheme.Read("[Colors:Button]\nBackgroundNormal=1,2,3\nDecorationFocus=10,20,30\n"u8);

        await Assert.That(palette.Button.Background).IsEqualTo(0xFF010203U);
        await Assert.That(palette.Accent).IsEqualTo(0xFF0A141EU);
    }

    /// <summary>Verifies that hex colours, a fourth alpha channel, spaces and Windows line ends are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_HexAlphaAndSpaces_AreRead()
    {
        var palette = KdeColorScheme.Read("[Colors:View]\r\nBackgroundNormal = #102030\r\nForegroundNormal=1, 2, 3, 128\r\n"u8);

        await Assert.That(palette.View.Background).IsEqualTo(0xFF102030U);
        await Assert.That(palette.View.Foreground).IsEqualTo(0x80010203U);
    }

    /// <summary>Verifies that a dark window background makes the scheme dark and fills missing roles from Breeze Dark.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_DarkWindow_FallsBackToBreezeDark()
    {
        var palette = KdeColorScheme.Read("[General]\nName=Night\n[Colors:Window]\nBackgroundNormal=10,10,10\n"u8);

        await Assert.That(palette.IsDark).IsTrue();
        await Assert.That(palette.Name).IsEqualTo("Night");
        await Assert.That(palette.Button).IsEqualTo(BreezePalettes.Dark.Button);
        await Assert.That(palette.Window.Foreground).IsEqualTo(BreezePalettes.Dark.Window.Foreground);
    }

    /// <summary>Verifies that comments, other groups and broken values are skipped without losing the rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_NoiseIsSkipped()
    {
        var palette = KdeColorScheme.Read("# comment\n[WM]\nactiveBackground=1,1,1\n[Colors:Header]\nBackgroundNormal=999,1,1\nForegroundNormal=4,5,6\nUnknown=1,2,3\n"u8);

        await Assert.That(palette.Header.Background).IsEqualTo(BreezePalettes.Light.Header.Background);
        await Assert.That(palette.Header.Foreground).IsEqualTo(0xFF040506U);
        await Assert.That(palette.IsDark).IsFalse();
    }

    /// <summary>Verifies every colour group is read, and lines that are comments, unfinished or out of place are skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_EveryGroup_AndOddLines()
    {
        var palette = KdeColorScheme.Read("""
            ; note

            [Colors:Selection]
            BackgroundNormal=1,1,1
            =5,5,5
            NoEquals
            [Colors:Tooltip]
            BackgroundNormal=2,2,2
            [Colors:Complementary]
            BackgroundNormal=3,3,3
            [Colors:Header]
            BackgroundNormal=4,4,4
            [Colors:Button
            BackgroundNormal=5,5,5
            [General]
            ColorScheme=Odd
            Name=Named
            [Colors:Unknown]
            BackgroundNormal=6,6,6
            Orphan=7,7,7
            """u8);

        await Assert.That(palette.Selection.Background).IsEqualTo(0xFF010101U);
        await Assert.That(palette.Tooltip.Background).IsEqualTo(0xFF020202U);
        await Assert.That(palette.Complementary.Background).IsEqualTo(0xFF030303U);
        await Assert.That(palette.Header.Background).IsEqualTo(0xFF040404U);
        await Assert.That(palette.Name).IsEqualTo("Named");
        await Assert.That(KdeColorScheme.Read("BackgroundNormal=1,1,1"u8).Name).IsNotEmpty();
    }

    /// <summary>Verifies which values are colours.</summary>
    /// <param name="value">The value.</param>
    /// <param name="expected">Whether it is a colour.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1,2,3", true)]
    [Arguments("1,2,3,4", true)]
    [Arguments("#abcdef", true)]
    [Arguments("#80abcdef", true)]
    [Arguments("1,2", false)]
    [Arguments("1,2,3,4,5", false)]
    [Arguments("256,0,0", false)]
    [Arguments("#abc", false)]
    [Arguments("", false)]
    public async Task TryParseColor_KnowsColours(string value, bool expected)
    {
        var parsed = KdeColorScheme.TryParseColor(Encoding.UTF8.GetBytes(value), out _);

        await Assert.That(parsed).IsEqualTo(expected);
    }
}
