// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the keyboard layout reader handles maps that are cut short, malformed, or written in less common ways.</summary>
public sealed class XkbKeymapEdgeCaseTests
{
    /// <summary>The key code the sample keys use.</summary>
    private const uint FirstKey = 20;

    /// <summary>The key code of the second sample key.</summary>
    private const uint SecondKey = 21;

    /// <summary>The key code of the third sample key.</summary>
    private const uint ThirdKey = 22;

    /// <summary>The key code of a key the map does not name.</summary>
    private const uint FarKey = 999;

    /// <summary>The second layout group.</summary>
    private const int SecondGroup = 1;

    /// <summary>The second level.</summary>
    private const int SecondLevel = 1;

    /// <summary>The Unicode value of the letter B.</summary>
    private const uint UpperB = 0x42;

    /// <summary>The length of a symbol name that is longer than the reader accepts.</summary>
    private const int TooLongName = 70;

    /// <summary>The start of a map up to its key codes.</summary>
    private const string KeycodesStart = "xkb_keymap { xkb_keycodes \"t\" { ";

    /// <summary>Verifies maps that stop before a section is complete give no layout, and never fail.</summary>
    /// <param name="text">The map text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("xkb_keymap { xkb_keycodes")]
    [Arguments("xkb_keymap { xkb_keycodes \"t\" { <A> = 8;")]
    [Arguments("xkb_keymap { xkb_symbols")]
    [Arguments("xkb_keymap { xkb_symbols \"t\" { ")]
    [Arguments("xkb_keymap { xkb_keycodes \"t\" { <A> = 8; }; xkb_symbols \"t\" { key <A>")]
    [Arguments("xkb_keymap { xkb_keycodes \"t\" { <A> = 8; }; xkb_symbols \"t\" { key <A> ;")]
    public async Task Truncated_GivesNoLayout(string text)
    {
        SkipUnlessLinux();

        await Assert.That(Parse(text)).IsNull();
    }

    /// <summary>Verifies a key list that stops before its closing brace still gives the keys read so far.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnclosedKey_KeepsItsSymbols()
    {
        SkipUnlessLinux();

        var keymap = Parse($"{KeycodesStart}<A> = {FirstKey}; }}; xkb_symbols \"t\" {{ key <A> {{ [ a ]");

        await Assert.That(keymap).IsNotNull();
        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'a');
    }

    /// <summary>Verifies comments of both kinds are skipped, including one that runs to the end of the text with no newline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Comments_AreSkipped()
    {
        SkipUnlessLinux();

        var keymap = Parse($"# a note\n{KeycodesStart}<A> = {FirstKey}; }}; xkb_symbols \"t\" {{ key <A> {{ [ a ] }}; }}; // the end");

        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'a');
    }

    /// <summary>Verifies an actions list that never closes ends the read without harm.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnclosedActionList_KeepsEarlierSymbols()
    {
        SkipUnlessLinux();

        var keymap = Parse($"{KeycodesStart}<A> = {FirstKey}; }}; xkb_symbols \"t\" {{ key <A> {{ [ a ], actions [ ");

        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'a');
    }

    /// <summary>Verifies key names that are malformed, aliased to nothing, or out of range are skipped and the rest of the map is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MalformedKeycodes_AreSkipped()
    {
        SkipUnlessLinux();
        var text = $"{KeycodesStart}<BAD1> 10; <BAD2> = x; <OK> = {FirstKey}; alias <A1>; alias <A2> <OK>; alias <A3> = <NOPE>; alias <A4> = <OK>; <BIG> = {FarKey}; }};"
            + " xkb_symbols \"t\" { key <OK> { [ a, b ] }; key <A4> { [ c ] }; key <BIG> { [ d ] }; key <UNKNOWN> { [ e ] }; };";

        var keymap = Parse(text);

        await Assert.That(keymap).IsNotNull();
        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'c');
        await Assert.That(keymap.Symbol(FirstKey, 0, SecondLevel)).IsEqualTo((uint)'b');
        await Assert.That(keymap.Symbol(FarKey, 0, 0)).IsEqualTo(0U);
    }

    /// <summary>Verifies levels written in braces take the first symbol, hex numbers are read, and names that are too long or unknown give nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Symbols_AreReadInEachForm()
    {
        SkipUnlessLinux();
        var longName = new string('x', TooLongName);
        var text = $"{KeycodesStart}<K1> = {FirstKey}; <K2> = {SecondKey}; <K3> = {ThirdKey}; }};"
            + $" xkb_symbols \"t\" {{ key <K1> {{ [ {{ a, b }}, c ] }}; key <K2> {{ [ 0x42, 0xZZ ] }}; key <K3> {{ [ {longName}, nosuchkeysymname ] }}; }};";

        var keymap = Parse(text);

        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'a');
        await Assert.That(keymap.Symbol(FirstKey, 0, SecondLevel)).IsEqualTo((uint)'c');
        await Assert.That(keymap.Symbol(SecondKey, 0, 0)).IsEqualTo(UpperB);
        await Assert.That(keymap.Symbol(SecondKey, 0, SecondLevel)).IsEqualTo(0U);
        await Assert.That(keymap.Symbol(ThirdKey, 0, 0)).IsEqualTo(0U);
        await Assert.That(keymap.Symbol(ThirdKey, 0, SecondLevel)).IsEqualTo(0U);
    }

    /// <summary>Verifies a symbols list with no group name goes to the next group, and a group name out of range does too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SymbolLists_WithoutAUsableGroupName_FollowOnInOrder()
    {
        SkipUnlessLinux();
        var text = $"{KeycodesStart}<G> = {FirstKey}; }}; xkb_symbols \"t\" {{ key <G> {{ symbols = [ a ], symbols[Group9] = [ b ] }}; }};";

        var keymap = Parse(text);

        await Assert.That(keymap!.Symbol(FirstKey, 0, 0)).IsEqualTo((uint)'a');
        await Assert.That(keymap.Symbol(FirstKey, SecondGroup, 0)).IsEqualTo((uint)'b');
        await Assert.That(keymap.GroupCount).IsEqualTo(SecondGroup + 1);
    }

    /// <summary>Skips a test where libX11, which names key symbols, is not available.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Key symbol names are looked up in libX11, which is on Linux.");
        }
    }

    /// <summary>Reads a map written as text.</summary>
    /// <param name="text">The map.</param>
    /// <returns>The layout, or <see langword="null"/> when the text names no keys.</returns>
    private static XkbKeymap? Parse(string text) => XkbKeymap.Parse(Encoding.UTF8.GetBytes(text));
}
