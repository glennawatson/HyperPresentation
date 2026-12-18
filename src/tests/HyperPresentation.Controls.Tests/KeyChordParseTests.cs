// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a key chord is read from text such as Ctrl+Shift+S, as a layout writes a shortcut.</summary>
public sealed class KeyChordParseTests
{
    /// <summary>Verifies that written chords are read with their modifiers and key.</summary>
    /// <param name="text">The text.</param>
    /// <param name="key">The key expected.</param>
    /// <param name="modifiers">The modifiers expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("S", Key.S, KeyModifiers.None)]
    [Arguments("Ctrl+S", Key.S, KeyModifiers.Control)]
    [Arguments("ctrl + shift + s", Key.S, KeyModifiers.Control | KeyModifiers.Shift)]
    [Arguments("Cmd+Z", Key.Z, KeyModifiers.Meta)]
    [Arguments("Command+Z", Key.Z, KeyModifiers.Meta)]
    [Arguments("Win+D", Key.D, KeyModifiers.Meta)]
    [Arguments("Alt+F4", Key.F4, KeyModifiers.Alt)]
    [Arguments("Control+1", Key.Digit1, KeyModifiers.Control)]
    [Arguments("Shift+Enter", Key.Enter, KeyModifiers.Shift)]
    public async Task Parse_ReadsModifiersAndKey(string text, Key key, KeyModifiers modifiers)
    {
        var chord = KeyChord.Parse(text);

        await Assert.That(chord).IsEqualTo(new(key, modifiers));
        await Assert.That(chord.IsEmpty).IsFalse();
    }

    /// <summary>Verifies that text that is no chord is refused, and the chord left empty.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("Ctrl+")]
    [Arguments("+S")]
    [Arguments("Ctrl+Nothing")]
    [Arguments("Hyper+S")]
    [Arguments("Ctrl+Ctrl+")]
    [Arguments("None+S")]
    [Arguments("1+S")]
    [Arguments("12")]
    [Arguments("999")]
    [Arguments("Other")]
    [Arguments("Ctrl+99")]
    public async Task TryParse_RefusesWhatIsNoChord(string? text)
    {
        var parsed = KeyChord.TryParse(text, out var chord);

        await Assert.That(parsed).IsFalse();
        await Assert.That(chord.IsEmpty).IsTrue();
        await Assert.That(() => KeyChord.Parse(text!)).Throws<FormatException>();
    }

    /// <summary>Verifies that a chord written from its parts is read back to the same parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Parse_ReadsBackWhatWasWritten()
    {
        Key[] keys = [Key.A, Key.Z, Key.F1, Key.Enter, Key.Digit5, Key.Tab];
        string[] names = ["Control", "Shift", "Alt", "Meta"];
        KeyModifiers[] modifiers = [KeyModifiers.Control, KeyModifiers.Shift, KeyModifiers.Alt, KeyModifiers.Meta];
        Gen.Select(Gen.Int[0, keys.Length - 1], Gen.Int[0, (1 << names.Length) - 1]).Sample(
            (key, mask) =>
            {
                var written = new List<string>();
                var expected = KeyModifiers.None;
                for (var i = 0; i < names.Length; i++)
                {
                    if ((mask & (1 << i)) == 0)
                    {
                        continue;
                    }

                    written.Add(names[i]);
                    expected |= modifiers[i];
                }

                written.Add(keys[key] == Key.Digit5 ? "5" : keys[key].ToString());
                return KeyChord.TryParse(string.Join('+', written), out var chord) && chord == new KeyChord(keys[key], expected);
            });

        await Assert.That(KeyChord.TryParse("Ctrl+A", out _)).IsTrue();
    }

    /// <summary>Verifies that no text makes the parser throw, and what it accepts is never the empty chord.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryParse_NeverThrowsAndNeverGivesAnEmptyChordForSuccess()
    {
        Gen.String[Gen.Char["Ctrl+aS1 "], 0, 8].Sample(static text => !KeyChord.TryParse(text, out var chord) || !chord.IsEmpty);

        await Assert.That(KeyChord.TryParse("S", out var found)).IsTrue();
        await Assert.That(found.Key).IsEqualTo(Key.S);
    }
}
