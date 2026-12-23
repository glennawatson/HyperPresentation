// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that the page's keys, buttons, modifiers and cursors are read as the toolkit's own.</summary>
public sealed class BrowserInputTests
{
    /// <summary>The page's number for the second button.</summary>
    private const double SecondButton = 2;

    /// <summary>The page's number for a button the toolkit does not follow.</summary>
    private const double FourthButton = 3;

    /// <summary>The page's bits for every button the toolkit follows, held together.</summary>
    private const double AllHeld = 7;

    /// <summary>The page's bits for a button the toolkit does not follow.</summary>
    private const double BackHeld = 8;

    /// <summary>The page's bits for all four modifier keys, with a bit above them the toolkit drops.</summary>
    private const double AllModifiersAndMore = 31;

    /// <summary>The largest number of bits a fuzzed event carries.</summary>
    private const int MostBits = 1 << 20;

    /// <summary>The longest fuzzed key name.</summary>
    private const int LongestName = 12;

    /// <summary>Verifies that a key is found by its word or by the character it types, in either case.</summary>
    /// <param name="name">The page's name for the key.</param>
    /// <param name="key">The key expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("ArrowLeft", Key.Left)]
    [Arguments("ArrowDown", Key.Down)]
    [Arguments("Backspace", Key.Back)]
    [Arguments("ContextMenu", Key.Menu)]
    [Arguments("F12", Key.F12)]
    [Arguments("a", Key.A)]
    [Arguments("Z", Key.Z)]
    [Arguments("7", Key.Digit7)]
    [Arguments(" ", Key.Space)]
    [Arguments("=", Key.Plus)]
    [Arguments(".", Key.Period)]
    [Arguments("é", Key.Other)]
    [Arguments("Unidentified", Key.Other)]
    [Arguments("", Key.Other)]
    public async Task KeyOf_FindsTheKey(string name, Key key) => await Assert.That(BrowserInput.KeyOf(name)).IsEqualTo(key);

    /// <summary>Verifies that a key types its character unless a shortcut key is held, and that AltGr still types.</summary>
    /// <param name="name">The page's name for the key.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="types">Whether the key types a character.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a", KeyModifiers.None, true)]
    [Arguments("A", KeyModifiers.Shift, true)]
    [Arguments("€", KeyModifiers.Control | KeyModifiers.Alt, true)]
    [Arguments("😀", KeyModifiers.None, true)]
    [Arguments("a", KeyModifiers.Alt, true)]
    [Arguments("a", KeyModifiers.Control, false)]
    [Arguments("a", KeyModifiers.Meta, false)]
    [Arguments("a", KeyModifiers.Meta | KeyModifiers.Alt | KeyModifiers.Control, false)]
    [Arguments("Enter", KeyModifiers.None, false)]
    [Arguments("ab", KeyModifiers.None, false)]
    [Arguments("", KeyModifiers.None, false)]
    [Arguments("\t", KeyModifiers.None, false)]
    public async Task TryTyped_TypesOnlyACharacterWithNoShortcut(string name, KeyModifiers held, bool types)
    {
        var typed = BrowserInput.TryTyped(name, held, out var character);

        await Assert.That(typed).IsEqualTo(types);
        await Assert.That(!types || character.ToString() == name).IsTrue();
    }

    /// <summary>Verifies that each pointer shape has a CSS cursor, and that a shape with none of its own gets the default.</summary>
    /// <param name="cursor">The shape.</param>
    /// <param name="css">The CSS cursor expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(PointerCursor.Arrow, "default")]
    [Arguments(PointerCursor.Hand, "pointer")]
    [Arguments(PointerCursor.Cross, "crosshair")]
    [Arguments(PointerCursor.Text, "text")]
    [Arguments(PointerCursor.Move, "move")]
    [Arguments(PointerCursor.ResizeAcross, "ew-resize")]
    [Arguments(PointerCursor.ResizeDown, "ns-resize")]
    public async Task CursorOf_NamesTheCssCursor(PointerCursor cursor, string css) => await Assert.That(BrowserInput.CursorOf(cursor)).IsEqualTo(css);

    /// <summary>Verifies that each kind of text asks an on-screen keyboard for the keys it needs.</summary>
    /// <param name="purpose">The kind of text.</param>
    /// <param name="mode">The HTML input mode expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextContentPurpose.Normal, "text")]
    [Arguments(TextContentPurpose.Password, "text")]
    [Arguments(TextContentPurpose.Digits, "numeric")]
    [Arguments(TextContentPurpose.Pin, "numeric")]
    [Arguments(TextContentPurpose.Number, "decimal")]
    [Arguments(TextContentPurpose.Phone, "tel")]
    [Arguments(TextContentPurpose.Url, "url")]
    [Arguments(TextContentPurpose.Email, "email")]
    public async Task InputModeOf_NamesTheKeyboard(TextContentPurpose purpose, string mode) => await Assert.That(BrowserInput.InputModeOf(purpose)).IsEqualTo(mode);

    /// <summary>Verifies that the button of a press, the buttons held and the modifier keys are read from the page's numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonsAndModifiers_AreRead()
    {
        await Assert.That(BrowserInput.Button(0)).IsEqualTo(PointerButtons.Left);
        await Assert.That(BrowserInput.Button(1)).IsEqualTo(PointerButtons.Middle);
        await Assert.That(BrowserInput.Button(SecondButton)).IsEqualTo(PointerButtons.Right);
        await Assert.That(BrowserInput.Button(FourthButton)).IsEqualTo(PointerButtons.None);
        await Assert.That(BrowserInput.Held(0)).IsEqualTo(PointerButtons.None);
        await Assert.That(BrowserInput.Held(AllHeld)).IsEqualTo(PointerButtons.Left | PointerButtons.Right | PointerButtons.Middle);
        await Assert.That(BrowserInput.Held(BackHeld)).IsEqualTo(PointerButtons.None);
        await Assert.That(BrowserInput.Modifiers(0)).IsEqualTo(KeyModifiers.None);
        await Assert.That(BrowserInput.Modifiers(AllModifiersAndMore))
            .IsEqualTo(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta);
        await Assert.That(static () => BrowserInput.KeyOf(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => BrowserInput.TryTyped(null!, KeyModifiers.None, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that any name the page could write is read without failing, and that what it types is the whole name.</summary>
    [Test]
    [Category("Fuzz")]
    public void KeyOfAndTryTyped_AnyName_NeverFailAndTypeTheWholeName() =>
        Gen.Select(Gen.String[0, LongestName], Gen.Int[0, MostBits]).Sample(
            static (name, bits) =>
            {
                var held = BrowserInput.Modifiers(bits);
                var key = BrowserInput.KeyOf(name);
                var typed = BrowserInput.TryTyped(name, held, out var character);
                return Enum.IsDefined(key)
                    && ((int)held >> sizeof(int)) == 0
                    && (!typed || (character.ToString() == name && !Rune.IsControl(character)));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that any buttons the page could write give only buttons the toolkit follows.</summary>
    [Test]
    [Category("Fuzz")]
    public void ButtonAndHeld_AnyNumber_GiveOnlyFollowedButtons() =>
        Gen.Double.Sample(
            static number =>
            {
                const PointerButtons followed = PointerButtons.Left | PointerButtons.Right | PointerButtons.Middle;
                return (BrowserInput.Button(number) & ~followed) == 0 && (BrowserInput.Held(number) & ~followed) == 0;
            },
            iter: FuzzCounts.Iterations);
}
