// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="InputConventions"/> and <see cref="ShortcutLabels"/> with any key, modifiers, desktop name and platform.</summary>
public sealed class ConventionsFuzzTests
{
    /// <summary>Verifies that detection always picks one of the four presets, and the platform flags win over the desktop name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Detect_AlwaysPicksAPresetThatMatchesThePlatform()
    {
        Gen.Select(FuzzInputs.Text, Gen.Bool, Gen.Bool).Sample(
            static (desktop, isMacOS, isWindows) => InputConventions.Detect(desktop, isMacOS, isWindows) == Expected(desktop, isMacOS, isWindows),
            iter: FuzzCounts.Iterations);

        await Assert.That(InputConventions.Detect(null, false, false)).IsEqualTo(InputConventions.Gnome);
    }

    /// <summary>Verifies that every shortcut label is empty only for no key, and shows each held modifier exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Label_ShowsEveryHeldModifierOnce()
    {
        Gen.Select(FuzzInputs.Conventions, Gen.Shuffle(Enum.GetValues<Key>()), FuzzInputs.Modifiers).Sample(
            static (conventions, keys, modifiers) => Array.TrueForAll(
                keys,
                key =>
                {
                    var label = ShortcutLabels.Label(conventions, key, modifiers);
                    if (key == Key.Other)
                    {
                        return label.Length == 0;
                    }

                    var prefix = Prefix(conventions.SymbolShortcuts, modifiers);
                    return label.Length > prefix.Length && label.StartsWith(prefix, StringComparison.Ordinal);
                }),
            iter: FuzzCounts.Iterations);

        await Assert.That(ShortcutLabels.Label(InputConventions.Windows, Key.Other, KeyModifiers.Control)).IsEmpty();
    }

    /// <summary>Gets the preset a platform and desktop must choose.</summary>
    /// <param name="desktop">The desktop name.</param>
    /// <param name="isMacOS">Whether the platform is macOS.</param>
    /// <param name="isWindows">Whether the platform is Windows.</param>
    /// <returns>The expected preset.</returns>
    private static InputConventions Expected(string? desktop, bool isMacOS, bool isWindows)
    {
        if (isMacOS)
        {
            return InputConventions.MacOS;
        }

        if (isWindows)
        {
            return InputConventions.Windows;
        }

        return desktop is not null && desktop.Contains("kde", StringComparison.OrdinalIgnoreCase) ? InputConventions.Kde : InputConventions.Gnome;
    }

    /// <summary>Writes the modifier marks a label must start with, in the platform's order.</summary>
    /// <param name="symbols">Whether the platform writes symbols.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <returns>The expected prefix.</returns>
    private static string Prefix(bool symbols, KeyModifiers modifiers)
    {
        static string Mark(KeyModifiers held, KeyModifiers modifier, string mark) => (held & modifier) != 0 ? mark : string.Empty;

        return symbols
            ? Mark(modifiers, KeyModifiers.Meta, "⌃") + Mark(modifiers, KeyModifiers.Alt, "⌥") + Mark(modifiers, KeyModifiers.Shift, "⇧") + Mark(modifiers, KeyModifiers.Control, "⌘")
            : Mark(modifiers, KeyModifiers.Control, "Ctrl+") + Mark(modifiers, KeyModifiers.Alt, "Alt+") + Mark(modifiers, KeyModifiers.Shift, "Shift+") + Mark(modifiers, KeyModifiers.Meta, "Meta+");
    }
}
