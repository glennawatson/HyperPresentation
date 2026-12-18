// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Verifies the keys whose symbols follow one another: the letters, the digits and the function keys.</summary>
public sealed class X11KeyRunTests
{
    /// <summary>The symbol of the letter a.</summary>
    private const uint LowerA = 'a';

    /// <summary>The symbol of the letter A.</summary>
    private const uint UpperA = 'A';

    /// <summary>The symbol of the digit 0.</summary>
    private const uint Zero = '0';

    /// <summary>The symbol of F1.</summary>
    private const uint FirstFunctionKey = 0xFFBE;

    /// <summary>Verifies each symbol of the runs finds the key of the same name, in either case for a letter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryLetterDigitAndFunctionKeyIsFound()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        for (var i = 0; i < letters.Length; i++)
        {
            var name = letters[i].ToString();
            await Assert.That(X11Input.ToKey(LowerA + (uint)i).ToString()).IsEqualTo(name);
            await Assert.That(X11Input.ToKey(UpperA + (uint)i).ToString()).IsEqualTo(name);
        }

        Key[] digits = [Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9];
        for (var i = 0; i < digits.Length; i++)
        {
            await Assert.That(X11Input.ToKey(Zero + (uint)i)).IsEqualTo(digits[i]);
        }

        Key[] functionKeys = [Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11, Key.F12];
        for (var i = 0; i < functionKeys.Length; i++)
        {
            await Assert.That(X11Input.ToKey(FirstFunctionKey + (uint)i)).IsEqualTo(functionKeys[i]);
        }
    }
}
