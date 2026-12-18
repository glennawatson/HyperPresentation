// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks chords are read and written as text without loss, in every form.</summary>
public sealed class KeyChordTextTests
{
    /// <summary>The longest text the fuzz makes.</summary>
    private const int LongestText = 20;

    /// <summary>The size of a destination too small for any chord.</summary>
    private const int TooSmall = 3;

    /// <summary>A key number that is no key.</summary>
    private const int NoSuchKey = 9999;

    /// <summary>The letters the fuzz builds text from.</summary>
    private const string Alphabet = "Ctrl+aSh iftDgt0123456789ÿ";

    /// <summary>Verifies a stored chord reads back as itself, as characters and as UTF-8.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Stored_RoundTrips()
    {
        KeyBindingTestKit.ChordsWithAKey.Sample(
            static chord =>
            {
                var text = KeyChordText.Write(chord);
                Span<byte> bytes = stackalloc byte[KeyChordText.LongestChord];
                return KeyChordText.TryParse(text, out var chars)
                    && chars == chord
                    && KeyChordText.TryFormat(chord, bytes, out var count)
                    && KeyChordText.TryParse(bytes[..count], out var utf8)
                    && utf8 == chord
                    && KeyChord.TryParse(text, out var viaChord)
                    && viaChord == chord;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(KeyChordText.Write(KeyBindingTestKit.Chord("Shift+Ctrl+P"))).IsEqualTo("Ctrl+Shift+P");
    }

    /// <summary>Verifies any text at all is either not a chord or reads to a chord that writes back to a chord that reads the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_NeverThrows_AndRereadsTheSame()
    {
        Gen.String[Gen.Char[Alphabet], 0, LongestText].Sample(
            static text => !KeyChordText.TryParse(text, out var chord) || (!chord.IsEmpty && KeyChordText.TryParse(KeyChordText.Write(chord), out var again) && again == chord),
            iter: FuzzCounts.Iterations);
        Gen.Byte.Array.Sample(static bytes => !KeyChordText.TryParse(bytes, out var chord) || !chord.IsEmpty, iter: FuzzCounts.Iterations);
        var tooLong = new string('a', KeyChordText.MaxLength + 1);

        await Assert.That(KeyChordText.TryParse("Ctrl++", out _)).IsFalse();
        await Assert.That(KeyChordText.TryParse(tooLong, out _)).IsFalse();
        await Assert.That(KeyChordText.TryParse(Encoding.UTF8.GetBytes(tooLong), out _)).IsFalse();
        await Assert.That(KeyChord.TryParse(null, out _)).IsFalse();
    }

    /// <summary>Verifies the words people read and screen readers say, on each platform.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadableAndSpoken_UseThePlatformsWords()
    {
        var chord = KeyBindingTestKit.Chord("Ctrl+Shift+P");
        var pageUp = KeyBindingTestKit.Chord("Alt+Meta+PageUp");

        await Assert.That(KeyChordText.Readable(InputConventions.Windows, chord)).IsEqualTo("Ctrl + Shift + P");
        await Assert.That(KeyChordText.Readable(InputConventions.MacOS, chord)).IsEqualTo("Cmd + Shift + P");
        await Assert.That(KeyChordText.Readable(InputConventions.Kde, pageUp)).IsEqualTo("Alt + Meta + Page Up");
        await Assert.That(KeyChordText.Spoken(InputConventions.Windows, chord)).IsEqualTo("Control plus Shift plus P");
        await Assert.That(KeyChordText.Spoken(InputConventions.MacOS, chord)).IsEqualTo("Command plus Shift plus P");
        await Assert.That(KeyChordText.Spoken(InputConventions.Windows, KeyBindingTestKit.Chord("Ctrl+Plus"))).IsEqualTo("Control plus Plus sign");
        await Assert.That(KeyChordText.Readable(InputConventions.Windows, default)).IsEmpty();
        await Assert.That(KeyChordText.Spoken(InputConventions.Windows, default)).IsEmpty();
        await Assert.That(KeyChordText.Write(default)).IsEmpty();
    }

    /// <summary>Verifies a chord that does not fit the destination is refused, and every key number fits the lookup tables.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryFormat_RefusesWhenTooSmall_AndEveryKeyHasASlot()
    {
        var all = true;
        foreach (var key in Enum.GetValues<Key>())
        {
            all &= key == Key.Other || (KeyBindingSnapshot.SlotOf(new(key, KeyModifiers.None)) >= 0 && KeyChordText.NameOf(key).Length > 0);
        }

        await Assert.That(Refused(KeyBindingTestKit.Chord("Ctrl+Alt+Shift+Meta+P"))).IsTrue();
        await Assert.That(all).IsTrue();
        await Assert.That(KeyChordText.NameOf((Key)NoSuchKey)).IsEmpty();
    }

    /// <summary>Verifies which chords type text in a text box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypesText_IsTrueOnlyForPrintableKeysWithoutAnActionModifier()
    {
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("J"))).IsTrue();
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("Shift+J"))).IsTrue();
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("3"))).IsTrue();
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("Space"))).IsTrue();
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("Ctrl+J"))).IsFalse();
        await Assert.That(KeyBindingQueries.TypesText(KeyBindingTestKit.Chord("Left"))).IsFalse();
        await Assert.That(KeyBindingQueries.TypesText(default)).IsFalse();
    }

    /// <summary>Gets whether a chord is refused by a character destination and a byte destination that are too small for it.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns><see langword="true"/> when both are refused.</returns>
    private static bool Refused(KeyChord chord)
    {
        Span<char> small = stackalloc char[TooSmall];
        Span<byte> smallBytes = stackalloc byte[TooSmall];
        return !KeyChordText.TryFormat(chord, small, out _) && !KeyChordText.TryFormat(chord, smallBytes, out _);
    }
}
