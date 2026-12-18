// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks the edge cases of changing a registry: defining again, partial default files, chords kept for later, and odd chords.</summary>
public sealed class KeyBindingEditsTests
{
    /// <summary>A key number no key has.</summary>
    private const int NoSuchKey = 9999;

    /// <summary>The chord Control and W.</summary>
    private const string CtrlW = "Ctrl+W";

    /// <summary>The chord Control and P.</summary>
    private const string CtrlP = "Ctrl+P";

    /// <summary>The chord Control and O.</summary>
    private const string CtrlO = "Ctrl+O";

    /// <summary>The chord Control and S.</summary>
    private const string CtrlS = "Ctrl+S";

    /// <summary>The new label of Save.</summary>
    private const string SaveAs = "Save as";

    /// <summary>The id of the control command that moves up.</summary>
    private const string UpId = "controls.up";

    /// <summary>The number two.</summary>
    private const int Two = 2;

    /// <summary>The kilobyte the pooled buffer test reads.</summary>
    private const int Kilobyte = 1024;

    /// <summary>The id of an action no registry defines.</summary>
    private const string UnknownId = "nope";

    /// <summary>The id of an action defined later.</summary>
    private const string LaterId = "plugin.later";

    /// <summary>Verifies defining an action again replaces its words and defaults and keeps only a person's real differences.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Define_Again_ReplacesWords_AndKeepsOnlyDifferences()
    {
        using KeyBindingRegistry registry = new();
        var first = KeyAction.ForApp(SaveId, "Save", "File", "Saves.", Chord(CtrlS));
        registry.Define(first);
        _ = registry.Set(SaveId, [Chord(CtrlW)]);
        var versionBefore = registry.Snapshot.Version;

        registry.Define(first);
        var versionSame = registry.Snapshot.Version;
        registry.Define(new KeyAction(SaveId, SaveAs, "Files", "New words.", KeyScopes.App, [Chord(CtrlS), Chord("F2")]));
        var renamed = registry.Snapshot.Bindings[registry.Snapshot.IndexOf(SaveId)];
        registry.Define(new KeyAction(SaveId, SaveAs, "Files", "New words.", KeyScopes.App, [Chord(CtrlW)]));
        var merged = registry.Snapshot.Bindings[registry.Snapshot.IndexOf(SaveId)];

        await Assert.That(versionSame).IsEqualTo(versionBefore);
        await Assert.That(renamed.Action.Label).IsEqualTo(SaveAs);
        await Assert.That(renamed.Standard.Length).IsEqualTo(Two);
        await Assert.That(Chords(registry.Snapshot, SaveId)).IsEqualTo(CtrlW);
        await Assert.That(renamed.IsChanged).IsTrue();
        await Assert.That(merged.IsChanged).IsFalse();
    }

    /// <summary>Verifies resetting an action nobody defined changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reset_OfAnUnknownAction_ChangesNothing()
    {
        using KeyBindingRegistry registry = new();

        await Assert.That(registry.Reset(UnknownId)).IsFalse();
        await Assert.That(registry.Take(UnknownId, default)).IsFalse();
    }

    /// <summary>Verifies a default file may name only some of an action's parts, and defines the actions it names that are new.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultFile_WithPartialEntries_KeepsWhatItDoesNotName()
    {
        using KeyBindingRegistry registry = new();
        var text = """
            { "version": 1, "bindings": [
              { "action": "controls.up", "label": "Go up" },
              { "action": "x.new" },
              { "action": "x.full", "label": "Full", "category": "Group", "description": "All parts.", "scope": "app", "chords": ["F3", "F3", "F4"] } ] }
            """u8;

        registry.LoadDefaults(text);
        var up = registry.Snapshot.Bindings[registry.Snapshot.IndexOf(UpId)];
        var added = registry.Snapshot.Bindings[registry.Snapshot.IndexOf("x.new")];
        var full = registry.Snapshot.Bindings[registry.Snapshot.IndexOf("x.full")];

        await Assert.That(up.Action.Label).IsEqualTo("Go up");
        await Assert.That(up.Standard.Length).IsEqualTo(1);
        await Assert.That(added.Action.Label).IsEqualTo("x.new");
        await Assert.That(added.Action.Category).IsEmpty();
        await Assert.That(added.Standard.IsEmpty).IsTrue();
        await Assert.That(Chords(registry.Snapshot, "x.full")).IsEqualTo("F3,F4");
        await Assert.That(full.Action.Description).IsEqualTo("All parts.");
    }

    /// <summary>Verifies overrides for actions not defined yet are kept, updated and applied once the action is defined, and entries with no chords are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overrides_ForActionsNotDefinedYet_AreKeptForLater()
    {
        using KeyBindingRegistry registry = new();
        var first = """
            { "version": 1, "bindings": [
              { "action": "a.one", "chords": ["F5"] },
              { "action": "plugin.later", "chords": ["F6"] },
              { "action": "plugin.later", "chords": ["F7"] },
              { "action": "controls.up" } ] }
            """u8;
        var second = """{ "version": 1, "bindings": [ { "action": "plugin.later", "chords": ["F8"] } ] }"""u8;

        var errors = registry.LoadOverrides(first);
        var kept = registry.ExportOverrides().Entries.Length;
        _ = registry.LoadOverrides(second);
        registry.Define(KeyAction.ForApp(LaterId, "Later", "Plugins", Chord("F1")));

        await Assert.That(errors.IsEmpty).IsTrue();
        await Assert.That(kept).IsEqualTo(Two);
        await Assert.That(Chords(registry.Snapshot, LaterId)).IsEqualTo("F8");
        await Assert.That(registry.Snapshot.Pending.Length).IsEqualTo(1);
        await Assert.That(registry.ResetAll()).IsTrue();
        await Assert.That(registry.Snapshot.Pending.IsEmpty).IsTrue();
    }

    /// <summary>Verifies empty and repeated chords are dropped when a person sets keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Set_DropsEmptyAndRepeatedChords()
    {
        using KeyBindingRegistry registry = new();

        _ = registry.Set(UpId, [default, Chord("F6"), Chord("F6"), Chord("F7")]);

        await Assert.That(Chords(registry, UpId)).IsEqualTo("F6,F7");
    }

    /// <summary>Verifies taking no chord removes every key from an action, and taking a chord from an action with several keeps its other keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Take_WithNoChord_Clears_AndKeepsTheOtherKeysOfTheLoser()
    {
        using KeyBindingRegistry registry = new();
        registry.Define([KeyAction.ForApp(SaveId, "Save", "File", Chord(CtrlS)), KeyAction.ForApp(OpenId, "Open", "File", Chord(CtrlO))]);
        _ = registry.Set(OpenId, [Chord(CtrlO), Chord(CtrlP)]);

        var taken = registry.Take(SaveId, Chord(CtrlO));
        var opensAfter = Chords(registry, OpenId);
        var cleared = registry.Take(SaveId, default);

        await Assert.That(taken).IsTrue();
        await Assert.That(opensAfter).IsEqualTo(CtrlP);
        await Assert.That(cleared).IsTrue();
        await Assert.That(Chords(registry, SaveId)).IsEmpty();
    }

    /// <summary>Verifies an action that names no scope is a host action, and a chord with a key no table holds is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OddActions_AreHandled()
    {
        using KeyBindingRegistry registry = new();
        var odd = new KeyChord((Key)NoSuchKey, KeyModifiers.None);
        registry.Define(new KeyAction("odd.host", "Odd", string.Empty, string.Empty, string.Empty, [Chord("F9"), odd]));
        registry.Define(new KeyAction("odd.control", "Odd control", string.Empty, string.Empty, KeyScopes.Controls, [odd]));
        var snapshot = registry.Snapshot;

        await Assert.That(snapshot.Bindings[snapshot.FindHostAction(Chord("F9"))].Action.Id).IsEqualTo("odd.host");
        await Assert.That(snapshot.FindHostAction(odd)).IsEqualTo(-1);
        await Assert.That(snapshot.Translate(odd)).IsEqualTo(odd);
        await Assert.That(KeyBindingSnapshot.SlotOf(odd)).IsEqualTo(-1);
    }

    /// <summary>Verifies a chord with no key does not fit, as characters or as UTF-8, and screen readers say the punctuation keys by name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChordText_RefusesAChordWithNoKey_AndSpeaksPunctuation()
    {
        var windows = InputConventions.Windows;

        await Assert.That(CannotFormat(default)).IsTrue();
        await Assert.That(KeyChordText.Spoken(windows, Chord("Ctrl+Comma"))).IsEqualTo("Control plus Comma");
        await Assert.That(KeyChordText.Spoken(windows, Chord("Ctrl+Period"))).IsEqualTo("Control plus Period");
        await Assert.That(KeyChordText.Spoken(windows, Chord("Ctrl+Minus"))).IsEqualTo("Control plus Minus sign");
        await Assert.That(KeyChordText.Spoken(windows, Chord("Escape"))).IsEqualTo("Escape");
        await Assert.That(KeyChordText.Spoken(windows, Chord("Delete"))).IsEqualTo("Delete");
    }

    /// <summary>Verifies returning a pooled buffer twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PooledBytes_CanBeDisposedTwice()
    {
        await using var stream = new MemoryStream(new byte[KeyBindingJson.MaxBytes / Kilobyte]);
        var bytes = await PooledBytes.ReadAsync(stream, KeyBindingJson.MaxBytes, CancellationToken.None);
        var length = bytes.Length;

        bytes.Dispose();
        bytes.Dispose();

        await Assert.That(length).IsEqualTo(KeyBindingJson.MaxBytes / Kilobyte);
    }

    /// <summary>Gets whether a chord is refused by both text forms.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns><see langword="true"/> when both refuse it.</returns>
    private static bool CannotFormat(KeyChord chord)
    {
        Span<char> characters = stackalloc char[KeyChordText.LongestChord];
        Span<byte> bytes = stackalloc byte[KeyChordText.LongestChord];
        return !KeyChordText.TryFormat(chord, characters, out _) && !KeyChordText.TryFormat(chord, bytes, out _);
    }
}
