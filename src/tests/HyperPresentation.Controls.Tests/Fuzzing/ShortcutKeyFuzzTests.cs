// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Presses any key with any modifiers while any control has the keyboard, in a window whose menu has an item for the key.</summary>
public sealed class ShortcutKeyFuzzTests
{
    /// <summary>The number of choices of what has the keyboard, counting nothing.</summary>
    private const int Focuses = 7;

    /// <summary>The modifiers a chord is made with.</summary>
    private const KeyModifiers Chord = KeyModifiers.Control | KeyModifiers.Alt;

    /// <summary>Verifies that a key chooses its item whenever the rules say it must, and never when they say it must not, whatever has the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKey_ChoosesItsItemOnlyAsTheRulesSay()
    {
        var cases = 0;
        var keys = Gen.Enum<Key>().Where(static key => key != Key.Other);
        var held = Gen.Int[0, (int)(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt)].Select(static bits => (KeyModifiers)bits);
        Gen.Select(keys, held, Gen.Int[0, Focuses - 1]).Sample(
            (key, modifiers, focus) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var window = new ShortcutWindow();
                _ = window.Add(key, modifiers);
                window.Focus(FocusOf(window, focus));
                var chosen = window.Press(key, modifiers) > 0;
                return Rule(key, modifiers) switch
                {
                    ShortcutOutcome.Always => chosen,
                    ShortcutOutcome.Never => !chosen,
                    _ => true,
                };
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Gets what the rules say about a key, whichever control has the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>The outcome.</returns>
    private static ShortcutOutcome Rule(Key key, KeyModifiers held)
    {
        if ((held & Chord) != 0)
        {
            // A text input keeps only the chords it edits with.
            return (held & KeyModifiers.Control) != 0 && !ShortcutKeys.Editing.Contains(key) ? ShortcutOutcome.Always : ShortcutOutcome.Depends;
        }

        if (ShortcutKeys.Typing.Contains(key))
        {
            return ShortcutOutcome.Never;
        }

        // No control here has a context menu, so even Shift with F10 reaches its item.
        return ShortcutKeys.Function.Contains(key) ? ShortcutOutcome.Always : ShortcutOutcome.Depends;
    }

    /// <summary>Picks what has the keyboard.</summary>
    /// <param name="window">The window.</param>
    /// <param name="focus">The choice.</param>
    /// <returns>The element, or <see langword="null"/> for none.</returns>
    private static IElement? FocusOf(ShortcutWindow window, int focus) => focus switch
    {
        0 => null,
        1 => window.Field,
        1 + 1 => window.Area,
        1 + 1 + 1 => window.Search,
        1 + 1 + 1 + 1 => window.Number,
        1 + 1 + 1 + 1 + 1 => window.Button,
        _ => window.Combo,
    };
}
