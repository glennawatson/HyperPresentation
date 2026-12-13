// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Conventions;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how shortcuts are written and which conventions a platform gets.</summary>
public sealed class ShortcutLabelsTests
{
    /// <summary>Verifies the words written for keys with names of their own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_NamesTheSpecialKeys()
    {
        var windows = InputConventions.Windows;

        await Assert.That(ShortcutLabels.Label(windows, Key.PageUp, KeyModifiers.None)).IsEqualTo("Page Up");
        await Assert.That(ShortcutLabels.Label(windows, Key.PageDown, KeyModifiers.None)).IsEqualTo("Page Down");
        await Assert.That(ShortcutLabels.Label(windows, Key.Escape, KeyModifiers.None)).IsEqualTo("Esc");
        await Assert.That(ShortcutLabels.Label(windows, Key.Delete, KeyModifiers.None)).IsEqualTo("Del");
        await Assert.That(ShortcutLabels.Label(windows, Key.Back, KeyModifiers.None)).IsEqualTo("Backspace");
        await Assert.That(ShortcutLabels.Label(windows, Key.Plus, KeyModifiers.Control)).IsEqualTo("Ctrl++");
        await Assert.That(ShortcutLabels.Label(windows, Key.Minus, KeyModifiers.Control)).IsEqualTo("Ctrl+-");
        await Assert.That(ShortcutLabels.Label(windows, Key.Comma, KeyModifiers.Meta)).IsEqualTo("Meta+,");
        await Assert.That(ShortcutLabels.Label(windows, Key.Period, KeyModifiers.None)).IsEqualTo(".");
        await Assert.That(ShortcutLabels.Label(windows, Key.Digit0, KeyModifiers.None)).IsEqualTo("0");
        await Assert.That(ShortcutLabels.Label(windows, Key.Digit1, KeyModifiers.None)).IsEqualTo("1");
        await Assert.That(ShortcutLabels.Label(windows, Key.F10, KeyModifiers.Alt | KeyModifiers.Shift)).IsEqualTo("Alt+Shift+F10");
        await Assert.That(ShortcutLabels.Label(windows, Key.Other, KeyModifiers.Control)).IsEmpty();
    }

    /// <summary>Verifies the symbols a Mac writes for the arrows and editing keys, and for each modifier in its order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_UsesSymbolsOnAMac()
    {
        var mac = InputConventions.MacOS;

        await Assert.That(ShortcutLabels.Label(mac, Key.Left, KeyModifiers.None)).IsEqualTo("←");
        await Assert.That(ShortcutLabels.Label(mac, Key.Right, KeyModifiers.None)).IsEqualTo("→");
        await Assert.That(ShortcutLabels.Label(mac, Key.Up, KeyModifiers.None)).IsEqualTo("↑");
        await Assert.That(ShortcutLabels.Label(mac, Key.Down, KeyModifiers.None)).IsEqualTo("↓");
        await Assert.That(ShortcutLabels.Label(mac, Key.Enter, KeyModifiers.None)).IsEqualTo("↩");
        await Assert.That(ShortcutLabels.Label(mac, Key.Escape, KeyModifiers.None)).IsEqualTo("⎋");
        await Assert.That(ShortcutLabels.Label(mac, Key.Delete, KeyModifiers.None)).IsEqualTo("⌦");
        await Assert.That(ShortcutLabels.Label(mac, Key.Tab, KeyModifiers.None)).IsEqualTo("⇥");
        await Assert.That(ShortcutLabels.Label(mac, Key.PageUp, KeyModifiers.None)).IsEqualTo("Page Up");
        await Assert.That(ShortcutLabels.Label(mac, Key.S, KeyModifiers.Meta | KeyModifiers.Alt | KeyModifiers.Shift | KeyModifiers.Control)).IsEqualTo("⌃⌥⇧⌘S");
        await Assert.That(ShortcutLabels.Label(mac, Key.Other, KeyModifiers.Control)).IsEmpty();
    }

    /// <summary>Verifies the conventions chosen for a desktop, whatever the system the test runs on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Detect_ChoosesByPlatformAndDesktop()
    {
        var kde = InputConventions.Detect("KDE");
        var gnome = InputConventions.Detect("GNOME");
        var none = InputConventions.Detect(null);

        if (OperatingSystem.IsMacOS())
        {
            await Assert.That(kde).IsEqualTo(InputConventions.MacOS);
            await Assert.That(none).IsEqualTo(InputConventions.MacOS);
        }
        else if (OperatingSystem.IsWindows())
        {
            await Assert.That(kde).IsEqualTo(InputConventions.Windows);
            await Assert.That(none).IsEqualTo(InputConventions.Windows);
        }
        else
        {
            await Assert.That(kde).IsEqualTo(InputConventions.Kde);
            await Assert.That(gnome).IsEqualTo(InputConventions.Gnome);
            await Assert.That(none).IsEqualTo(InputConventions.Gnome);
        }

        await Assert.That(InputConventions.FromEnvironment().Word).IsNotEqualTo(KeyModifiers.None);
    }

    /// <summary>Verifies that macOS and Windows win over the desktop name, and Linux follows the desktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Detect_PlatformFlagsWinOverTheDesktop()
    {
        await Assert.That(InputConventions.Detect("KDE", true, false)).IsEqualTo(InputConventions.MacOS);
        await Assert.That(InputConventions.Detect("KDE", false, true)).IsEqualTo(InputConventions.Windows);
        await Assert.That(InputConventions.Detect("plasma:kde", false, false)).IsEqualTo(InputConventions.Kde);
        await Assert.That(InputConventions.Detect(null, false, false)).IsEqualTo(InputConventions.Gnome);
    }

    /// <summary>Verifies that digit keys are written as their figure.</summary>
    /// <param name="key">The digit key.</param>
    /// <param name="label">The expected label.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Digit0, "0")]
    [Arguments(Key.Digit2, "2")]
    [Arguments(Key.Digit3, "3")]
    [Arguments(Key.Digit4, "4")]
    [Arguments(Key.Digit5, "5")]
    [Arguments(Key.Digit6, "6")]
    [Arguments(Key.Digit7, "7")]
    [Arguments(Key.Digit8, "8")]
    [Arguments(Key.Digit9, "9")]
    [Arguments(Key.Insert, "Insert")]
    public async Task Label_WritesDigitsAsFigures(Key key, string label) =>
        await Assert.That(ShortcutLabels.Label(InputConventions.Gnome, key, KeyModifiers.None)).IsEqualTo(label);
}
