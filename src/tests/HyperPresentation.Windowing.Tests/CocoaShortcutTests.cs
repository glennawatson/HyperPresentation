// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Menu item shortcuts as the macOS menu bar shows them. The reading is plain text work, so the tests run on every operating system.</summary>
[SupportedOSPlatform("macos")]
public sealed class CocoaShortcutTests
{
    /// <summary>The Command key's modifier flag.</summary>
    private const ulong CommandKey = 1 << 20;

    /// <summary>The Shift key's modifier flag.</summary>
    private const ulong ShiftKey = 1 << 17;

    /// <summary>The Option key's modifier flag.</summary>
    private const ulong OptionKey = 1 << 19;

    /// <summary>An item with no shortcut has an empty key, never a missing one, because AppKit is handed the key as a string.</summary>
    /// <param name="gesture">The shortcut as the app writes it.</param>
    /// <returns>A task that completes when the test finishes.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("Ctrl+Insert")]
    public async Task NoShortcutHasAnEmptyKey(string? gesture)
    {
        var shortcut = CocoaShortcut.From(gesture);

        await Assert.That(shortcut).IsEqualTo(CocoaShortcut.None);
        await Assert.That(shortcut.Key).IsEqualTo(string.Empty);
    }

    /// <summary>A Control shortcut shows with Command, and its letter in lower case.</summary>
    /// <returns>A task that completes when the test finishes.</returns>
    [Test]
    public async Task ControlShortcutShowsWithCommand()
    {
        var shortcut = CocoaShortcut.From("Ctrl+Shift+Z");

        await Assert.That(shortcut.Key).IsEqualTo("z");
        await Assert.That(shortcut.Modifiers).IsEqualTo(CommandKey | ShiftKey);
    }

    /// <summary>The modifier names Cmd, Option and Alt are read, and an unknown name adds nothing.</summary>
    /// <returns>A task that completes when the test finishes.</returns>
    [Test]
    public async Task ModifierNamesAreRead()
    {
        await Assert.That(CocoaShortcut.From("Cmd+S").Modifiers).IsEqualTo(CommandKey);
        await Assert.That(CocoaShortcut.From("Option+S").Modifiers).IsEqualTo(OptionKey);
        await Assert.That(CocoaShortcut.From("Alt+Shift+S").Modifiers).IsEqualTo(OptionKey | ShiftKey);
        await Assert.That(CocoaShortcut.From("Hyper+S").Modifiers).IsEqualTo(0UL);
    }

    /// <summary>A key alone has no modifiers, and a plus as the key is written as a second plus.</summary>
    /// <returns>A task that completes when the test finishes.</returns>
    [Test]
    public async Task KeyAloneAndPlusKey()
    {
        CocoaShortcut delete = new("", 0);
        CocoaShortcut command = new("+", CommandKey);

        await Assert.That(CocoaShortcut.From("Delete")).IsEqualTo(delete);
        await Assert.That(CocoaShortcut.From("Ctrl++")).IsEqualTo(command);
    }

    /// <summary>Named keys are found whatever their case.</summary>
    /// <param name="name">The key's name.</param>
    /// <param name="key">The character AppKit shows.</param>
    /// <returns>A task that completes when the test finishes.</returns>
    [Test]
    [Arguments("Del", "")]
    [Arguments("backspace", "\b")]
    [Arguments("Home", "")]
    [Arguments("End", "")]
    [Arguments("PageUp", "")]
    [Arguments("PageDown", "")]
    [Arguments("Up", "")]
    [Arguments("Down", "")]
    [Arguments("Left", "")]
    [Arguments("Right", "")]
    [Arguments("TAB", "\t")]
    [Arguments("Enter", "\r")]
    [Arguments("Esc", "\u001B")]
    [Arguments("Escape", "\u001B")]
    [Arguments("Space", " ")]
    [Arguments("Plus", "+")]
    [Arguments("Minus", "-")]
    [Arguments("F1", "")]
    [Arguments("F12", "")]
    public async Task NamedKeysHaveTheirCharacters(string name, string key) => await Assert.That(CocoaShortcut.From(name).Key).IsEqualTo(key);
}
