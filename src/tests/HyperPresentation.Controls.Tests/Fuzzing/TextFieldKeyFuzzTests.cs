// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks a text field's caret, selection and deletion keys against a model that walks the text one code point at a time.</summary>
public sealed class TextFieldKeyFuzzTests
{
    /// <summary>The most keys in a case.</summary>
    private const int MostKeys = 16;

    /// <summary>The most parts a text has.</summary>
    private const int MostParts = 8;

    /// <summary>The parts texts are made of, a character outside the basic plane included.</summary>
    private static readonly string[] Parts = ["a", "b", " ", "é", "😀"];

    /// <summary>The keys pressed.</summary>
    private static readonly Key[] Keys = [Key.Other, Key.Left, Key.Right, Key.Home, Key.End, Key.Up, Key.Down, Key.Back, Key.Delete, Key.Tab, Key.Escape, Key.Enter];

    /// <summary>The platforms' habits.</summary>
    private static readonly InputConventions[] Platforms = [InputConventions.MacOS, InputConventions.Windows, InputConventions.Kde, InputConventions.Gnome];

    /// <summary>Gets one case: a text, a selection, a platform and the keys pressed with their modifiers.</summary>
    private static Gen<KeyCase> Cases { get; } = Gen.Select(
        Gen.Int[0, Parts.Length - 1].Array[0, MostParts],
        Gen.Int[0, MostParts],
        Gen.Int[0, MostParts],
        Gen.Int[0, Platforms.Length - 1],
        Gen.Select(Gen.Int[0, Keys.Length - 1], Gen.Bool, Gen.Bool, Gen.Bool, static (key, shift, control, alt) =>
            new KeyStroke(Keys[key], (shift ? KeyModifiers.Shift : KeyModifiers.None) | (control ? KeyModifiers.Control : KeyModifiers.None) | (alt ? KeyModifiers.Alt : KeyModifiers.None)))
            .Array[0, MostKeys],
        static (parts, anchor, caret, platform, strokes) => new KeyCase(parts, anchor, caret, Platforms[platform], strokes));

    /// <summary>Verifies every key leaves the field's text, caret and selection as the model says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Keys_MoveTheCaretAsAModelSays()
    {
        var cases = 0;
        Cases.Sample(
            shape =>
            {
                _ = Interlocked.Increment(ref cases);
                return Holds(shape);
            },
            print: static c => $"{string.Join(',', c.Parts)} {c.Anchor} {c.Place} {c.Platform} {string.Join(' ', c.Strokes.Select(static s => $"{s.Key}+{s.Held}"))}",
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Presses a case's keys in a field and the model, comparing after each.</summary>
    /// <param name="shape">The case.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Holds(KeyCase shape)
    {
        var text = new StringBuilder();
        var stops = new List<int> { 0 };
        foreach (var part in shape.Parts)
        {
            stops.Add(text.Append(Parts[part]).Length);
        }

        var first = stops[shape.Anchor % stops.Count];
        var second = stops[shape.Place % stops.Count];
        var model = new Caret(text.ToString(), Math.Min(first, second), Math.Max(first, second));
        using var field = new TextField { Text = model.Text };
        field.Select(model.Anchor, model.Place - model.Anchor);
        foreach (var stroke in shape.Strokes)
        {
            _ = ElementTextInput.Key(field, stroke.Key, stroke.Held, null, shape.Platform);
            model = Apply(model, stroke, shape.Platform);
            if (field.Text != model.Text || field.Caret != model.Place || field.SelectionStart != Math.Min(model.Anchor, model.Place)
                || field.SelectionLength != Math.Abs(model.Anchor - model.Place))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Works out what a key does.</summary>
    /// <param name="before">The text and caret before.</param>
    /// <param name="stroke">The key.</param>
    /// <param name="platform">The platform's habits.</param>
    /// <returns>The text and caret after.</returns>
    private static Caret Apply(Caret before, KeyStroke stroke, InputConventions platform)
    {
        if (stroke.Key is Key.Back or Key.Delete)
        {
            return Delete(before, stroke.Key == Key.Back);
        }

        var extend = (stroke.Held & KeyModifiers.Shift) != 0;
        return Target(before, stroke, platform, extend) is { } place ? before with { Anchor = extend ? before.Anchor : place, Place = place } : before;
    }

    /// <summary>Works out where a key moves the caret.</summary>
    /// <param name="before">The text and caret before.</param>
    /// <param name="stroke">The key.</param>
    /// <param name="platform">The platform's habits.</param>
    /// <param name="extend">Whether Shift is held.</param>
    /// <returns>The place, or <see langword="null"/> when the key moves nothing.</returns>
    private static int? Target(Caret before, KeyStroke stroke, InputConventions platform, bool extend)
    {
        var toEnd = platform.CommandArrows && (stroke.Held & KeyModifiers.Control) != 0;
        var key = stroke.Key switch
        {
            Key.Left when toEnd => Key.Home,
            Key.Right when toEnd => Key.End,
            _ => stroke.Key,
        };
        return key switch
        {
            Key.Home => 0,
            Key.End => before.Text.Length,
            Key.Left or Key.Right => Arrow(before, key == Key.Left ? -1 : 1, extend, !toEnd && (stroke.Held & platform.Word) != 0),
            _ => null,
        };
    }

    /// <summary>Works out where an arrow goes: an end of the selection it collapses, a word away or a code point away.</summary>
    /// <param name="before">The text and caret before.</param>
    /// <param name="direction">1 forward, -1 back.</param>
    /// <param name="extend">Whether Shift is held.</param>
    /// <param name="byWord">Whether the word modifier is held.</param>
    /// <returns>The place.</returns>
    private static int Arrow(Caret before, int direction, bool extend, bool byWord)
    {
        if (!extend && before.Anchor != before.Place)
        {
            return direction < 0 ? Math.Min(before.Anchor, before.Place) : Math.Max(before.Anchor, before.Place);
        }

        return byWord ? Word(before.Text, before.Place, direction) : Step(before.Text, before.Place, direction);
    }

    /// <summary>Deletes the selection, or the code point on one side of the caret.</summary>
    /// <param name="before">The text and caret before.</param>
    /// <param name="backward">Whether it is the code point before.</param>
    /// <returns>The text and caret after.</returns>
    private static Caret Delete(Caret before, bool backward)
    {
        var start = Math.Min(before.Anchor, before.Place);
        var end = Math.Max(before.Anchor, before.Place);
        if (start == end)
        {
            start = backward ? Step(before.Text, start, -1) : start;
            end = backward ? end : Step(before.Text, end, 1);
        }

        return new(before.Text.Remove(start, end - start), start, start);
    }

    /// <summary>Gets the place one code point away, staying inside the text.</summary>
    /// <param name="text">The text walked.</param>
    /// <param name="from">Where the step starts.</param>
    /// <param name="direction">Positive to step forward, negative back.</param>
    /// <returns>Where the step ends.</returns>
    private static int Step(string text, int from, int direction)
    {
        var to = Math.Clamp(from + direction, 0, text.Length);
        return to > 0 && to < text.Length && char.IsLowSurrogate(text[to]) ? to + direction : to;
    }

    /// <summary>Gets the place past the spaces and then the word in one direction.</summary>
    /// <param name="text">The text searched.</param>
    /// <param name="from">Where the search starts.</param>
    /// <param name="direction">Positive to search forward, negative back.</param>
    /// <returns>Where the word ends.</returns>
    private static int Word(string text, int from, int direction)
    {
        var at = from;
        var offset = direction > 0 ? 0 : -1;
        foreach (var spaces in (bool[])[true, false])
        {
            while (at + offset >= 0 && at + offset < text.Length && char.IsWhiteSpace(text[at + offset]) == spaces)
            {
                at += direction;
            }
        }

        return at;
    }

    /// <summary>A key with the modifiers held.</summary>
    /// <param name="Key">Which key is pressed.</param>
    /// <param name="Held">The modifiers held with it.</param>
    private sealed record KeyStroke(Key Key, KeyModifiers Held);

    /// <summary>One case.</summary>
    /// <param name="Parts">The parts of the text.</param>
    /// <param name="Anchor">Picks where the selection starts.</param>
    /// <param name="Place">Picks where the caret is.</param>
    /// <param name="Platform">Which platform's habits apply.</param>
    /// <param name="Strokes">The keys pressed.</param>
    private sealed record KeyCase(int[] Parts, int Anchor, int Place, InputConventions Platform, KeyStroke[] Strokes);

    /// <summary>The model's text and selection.</summary>
    /// <param name="Text">What the field holds.</param>
    /// <param name="Anchor">Where the selection started.</param>
    /// <param name="Place">The caret's place.</param>
    private sealed record Caret(string Text, int Anchor, int Place);
}
