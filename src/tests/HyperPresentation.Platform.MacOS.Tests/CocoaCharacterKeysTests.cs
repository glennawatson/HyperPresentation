// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Checks letters and digits are found by the character a key makes, not the place it is on a US keyboard.</summary>
public sealed class CocoaCharacterKeysTests
{
    /// <summary>The key code of the key marked A on a US keyboard.</summary>
    private const ushort UsA = 0x00;

    /// <summary>The key code of the key marked Q on a US keyboard, which is marked A on an AZERTY one.</summary>
    private const ushort UsQ = 0x0C;

    /// <summary>The key code of the left arrow.</summary>
    private const ushort Left = 0x7B;

    /// <summary>The private use character AppKit gives the left arrow.</summary>
    private const string LeftArrow = "\uF702";

    /// <summary>Verifies an AZERTY keyboard's letters are found by their characters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AzertyKeys_AreFoundByTheirCharacters()
    {
        await Assert.That(CocoaInput.ToKey(UsA, "q")).IsEqualTo(Key.Q);
        await Assert.That(CocoaInput.ToKey(UsQ, "a")).IsEqualTo(Key.A);
        await Assert.That(CocoaInput.ToKey(UsQ, "A")).IsEqualTo(Key.A);
    }

    /// <summary>Verifies a key with no letter or digit, or a character not on its own, is found by its code.</summary>
    /// <param name="code">The key code.</param>
    /// <param name="characters">The characters the key makes.</param>
    /// <param name="expected">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Left, LeftArrow, Key.Left)]
    [Arguments(UsA, null, Key.A)]
    [Arguments(UsA, "", Key.A)]
    [Arguments(UsA, "\u00e9", Key.A)]
    [Arguments(UsA, "qq", Key.A)]
    public async Task OtherKeys_AreFoundByTheirCode(ushort code, string? characters, Key expected) =>
        await Assert.That(CocoaInput.ToKey(code, characters)).IsEqualTo(expected);

    /// <summary>Fuzzes every letter and digit: a key is the one its character names, whatever its code.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyLetterOrDigit_IsFoundByItsCharacter() =>
        Gen.Select(Gen.UShort, Gen.Char['a', 'z'], Gen.Bool).Sample(
            static (code, letter, upper) =>
            {
                var text = (upper ? char.ToUpperInvariant(letter) : letter).ToString();
                return CocoaInput.ToKey(code, text) == CocoaInput.ToKey(UsA, text) && CocoaInput.ToKey(code, text) != Key.Other;
            },
            iter: FuzzCounts.Iterations);
}
