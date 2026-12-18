// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Tests.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="KeyChordText"/> with any chords and any text.</summary>
public sealed class KeyChordTextFuzzTests
{
    /// <summary>Verifies that a chord written as text or bytes reads back, fits the longest length, and is refused a destination one short.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Write_AnyChord_ReadsBack()
    {
        var checkedCases = 0;
        KeyBindingTestKit.AnyChord.Sample(
            chord =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var text = KeyChordText.Write(chord);
                var named = KeyChordText.NameOf(chord.Key).Length > 0;
                return text.Length == 0 ? !named || chord.IsEmpty : RoundTrips(chord, text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any text or bytes are read or refused without failing, and that every chord with a name reads aloud and on screen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ParseAndSpeak_AnyTextAndChord_NeverFail()
    {
        InputConventions[] conventions = [InputConventions.MacOS, InputConventions.Windows, InputConventions.Kde, InputConventions.Gnome];
        var checkedCases = 0;
        Gen.Select(Gen.String, Gen.Byte.Array, KeyBindingTestKit.AnyChord, Gen.Int[0, conventions.Length - 1]).Sample(
            (text, bytes, chord, desktop) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fromText = !KeyChordText.TryParse(text.AsSpan(), out var read) || (KeyChordText.TryParse(KeyChordText.Write(read).AsSpan(), out var again) && again == read);
                _ = KeyChordText.TryParse(bytes.AsSpan(), out _);
                var readable = KeyChordText.Readable(conventions[desktop], chord);
                var spoken = KeyChordText.Spoken(conventions[desktop], chord);
                return fromText && (KeyChordText.Write(chord).Length == 0) == (readable.Length == 0) && (readable.Length == 0) == (spoken.Length == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether a written chord reads back from both forms, and neither form fits one place short.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="text">Its stored text.</param>
    /// <returns>Whether it does.</returns>
    private static bool RoundTrips(KeyChord chord, string text)
    {
        var chars = new char[KeyChordText.MaxLength];
        var bytes = new byte[KeyChordText.MaxLength];
        var formatted = KeyChordText.TryFormat(chord, chars, out var written) && KeyChordText.TryFormat(chord, bytes, out var count) && count == written;
        return formatted && text.Length <= KeyChordText.MaxLength && chars.AsSpan(0, written).SequenceEqual(text) && Encoding.UTF8.GetString(bytes, 0, written) == text
            && ReadsBack(chord, text, bytes.AsSpan(0, written))
            && !KeyChordText.TryFormat(chord, chars.AsSpan(0, written - 1), out _) && !KeyChordText.TryFormat(chord, bytes.AsSpan(0, written - 1), out _);
    }

    /// <summary>Tells whether both forms read as the chord.</summary>
    /// <param name="chord">The chord.</param>
    /// <param name="text">The text.</param>
    /// <param name="utf8">The bytes.</param>
    /// <returns>Whether they do.</returns>
    private static bool ReadsBack(KeyChord chord, string text, ReadOnlySpan<byte> utf8) =>
        KeyChordText.TryParse(text.AsSpan(), out var read) && read == chord && KeyChordText.TryParse(utf8, out var fromBytes) && fromBytes == chord;
}
