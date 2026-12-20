// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks the table of keys: the defaults change nothing, rebinding turns keys, and changes layer, undo and report.</summary>
public sealed class KeyBindingRegistryTests
{
    /// <summary>How many changes the bounded history test makes.</summary>
    private const int ManyChanges = 100;

    /// <summary>How many changes the report test makes: the definition, a key set, a reset, the keys removed and everything reset.</summary>
    private const int ReportedChanges = 5;

    /// <summary>How many changes undo keeps.</summary>
    private const int KeptChanges = 64;

    /// <summary>The window size of the input tests.</summary>
    private const int Size = 400;

    /// <summary>The chord Save starts on.</summary>
    private const string CtrlS = "Ctrl+S";

    /// <summary>The action id of the control command that moves up.</summary>
    private const string UpId = "controls.up";

    /// <summary>The action id of the control command that moves down.</summary>
    private const string DownId = "controls.down";

    /// <summary>The chord Left is.</summary>
    private const string Left = "Left";

    /// <summary>The chord Ctrl+K.</summary>
    private const string CtrlK = "Ctrl+K";

    /// <summary>The chord Ctrl+H.</summary>
    private const string CtrlH = "Ctrl+H";

    /// <summary>How many entries a two entry file or a two action group holds.</summary>
    private const int Two = 2;

    /// <summary>The line of the bad entry in the lenient test.</summary>
    private const int ErrorLine = 4;

    /// <summary>The host action that saves.</summary>
    private static readonly KeyAction Save = KeyAction.ForApp(SaveId, "Save", "File", "Saves the document.", Chord(CtrlS));

    /// <summary>A second host action, which starts on a chord the first does not use.</summary>
    private static readonly KeyAction Open = KeyAction.ForApp(OpenId, "Open", "File", Chord("Ctrl+O"));

    /// <summary>Verifies that with nothing changed every chord reaches the controls exactly as it was pressed, for every chord there is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Defaults_ChangeNothing()
    {
        var snapshot = new KeyBindingRegistry().Snapshot;
        AnyChord.Sample(chord => snapshot.Translate(chord) == chord, iter: FuzzCounts.Iterations);
        var defaults = new HashSet<KeyChord>();
        foreach (var action in ControlKeyActions.All)
        {
            _ = defaults.Add(action.Defaults[0]);
        }

        await Assert.That(defaults.Count).IsEqualTo(ControlKeyActions.All.Length);
    }

    /// <summary>Verifies a rebound command takes its new key, its old key does nothing, and Shift stays with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rebinding_TurnsTheNewKey_AndSilencesTheOldOne()
    {
        var registry = new KeyBindingRegistry();
        _ = registry.Set("controls.left", [Chord(CtrlH)]);
        var snapshot = registry.Snapshot;

        await Assert.That(Translated(snapshot, CtrlH)).IsEqualTo(Left);
        await Assert.That(Translated(snapshot, "Ctrl+Shift+H")).IsEqualTo("Shift+Left");
        await Assert.That(Translated(snapshot, Left)).IsEmpty();
        await Assert.That(Translated(snapshot, "Shift+Left")).IsEmpty();
        await Assert.That(Translated(snapshot, "Ctrl+Left")).IsEqualTo("Ctrl+Left");
        await Assert.That(Translated(snapshot, "Right")).IsEqualTo("Right");
    }

    /// <summary>Verifies host actions are found by chord, in their own scope, and are not mixed up with the controls' commands.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostActions_AreFoundByChord_InTheirOwnScope()
    {
        var registry = new KeyBindingRegistry();
        registry.Define([Save, Open]);
        var snapshot = registry.Snapshot;
        var save = snapshot.FindHostAction(Chord(CtrlS));

        await Assert.That(snapshot.Bindings[save].Action.Id).IsEqualTo(SaveId);
        await Assert.That(snapshot.FindHostAction(Chord(Left))).IsEqualTo(-1);
        await Assert.That(snapshot.FindHostAction(default)).IsEqualTo(-1);
        await Assert.That(snapshot.Find(KeyScopes.Controls, Chord(Left))).IsGreaterThanOrEqualTo(0);
        await Assert.That(snapshot.Find(KeyScopes.App, Chord(Left))).IsEqualTo(-1);
        await Assert.That(snapshot.Find("nowhere", Chord(CtrlS))).IsEqualTo(-1);
        await Assert.That(snapshot.Scopes.ToArray()).Contains(KeyScopes.App);
        await Assert.That(snapshot.IndexOf(OpenId.AsSpan())).IsGreaterThanOrEqualTo(0);
        await Assert.That(snapshot.IndexOf("nope")).IsEqualTo(-1);
        await Assert.That(snapshot.IndexOf("nope".AsSpan())).IsEqualTo(-1);
        await Assert.That(snapshot.TryGet("nope", out _)).IsFalse();
    }

    /// <summary>Verifies conflicts are found within a scope only, and Take moves a chord in one change that one undo reverses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Conflicts_AreWithinAScope_AndTakeFixesThemInOneUndoableStep()
    {
        var registry = new KeyBindingRegistry();
        registry.Define([Save, Open]);
        var chord = Chord(CtrlS);

        var others = registry.Snapshot.Conflicts(OpenId, chord);
        _ = registry.Set(OpenId, [chord]);
        var all = registry.Snapshot.AllConflicts();
        var taken = registry.Take(SaveId, chord);
        var afterTake = $"{Chords(registry, OpenId)}|{Chords(registry, SaveId)}";
        var undone = registry.Undo();

        await Assert.That(others.Length).IsEqualTo(1);
        await Assert.That(others[0].Action.Id).IsEqualTo(SaveId);
        await Assert.That(all.Length).IsEqualTo(1);
        await Assert.That(taken).IsTrue();
        await Assert.That(afterTake).IsEqualTo($"|{CtrlS}");
        await Assert.That(undone).IsTrue();
        await Assert.That(Chords(registry, OpenId)).IsEqualTo(CtrlS);
        await Assert.That(registry.Snapshot.Conflicts(SaveId, default).IsEmpty).IsTrue();
        await Assert.That(registry.Snapshot.Conflicts("unknown", chord).IsEmpty).IsTrue();
        await Assert.That(registry.Take("unknown", chord)).IsFalse();
    }

    /// <summary>Verifies set, reset, reset all and undo keep only differences, report each change once, and ignore no-ops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetResetUndo_KeepOnlyDifferences_AndReport()
    {
        var registry = new KeyBindingRegistry();
        var actions = 0;
        var changes = new List<KeyBindingSnapshot>();
        using var defined = registry.ActionsChanged.SubscribeSafe(_ => actions += changes.Count + 1);
        using var watch = registry.Changed.SubscribeSafe(changes.Add);
        registry.Define(Save);
        var other = Chord("Ctrl+W");

        var set = registry.Set(SaveId, [other, other]);
        var same = registry.Set(SaveId, [other]);
        var exported = registry.ExportOverrides();
        var resetOne = registry.Reset(SaveId);
        var resetAgain = registry.Reset(SaveId);
        var backToDefaults = registry.Set(SaveId, [Chord(CtrlS)]);
        _ = registry.Set(SaveId, []);
        var resetAll = registry.ResetAll();
        var resetAllAgain = registry.ResetAll();
        var unknown = registry.Set("nope", [other]);

        await Assert.That(set).IsTrue();
        await Assert.That(same).IsFalse();
        await Assert.That(exported.Entries.Length).IsEqualTo(1);
        await Assert.That(exported.Entries[0].Chords!.Value.Length).IsEqualTo(1);
        await Assert.That(resetOne).IsTrue();
        await Assert.That(resetAgain).IsFalse();
        await Assert.That(backToDefaults).IsFalse();
        await Assert.That(resetAll).IsTrue();
        await Assert.That(resetAllAgain).IsFalse();
        await Assert.That(unknown).IsFalse();
        await Assert.That(registry.ExportOverrides().Entries.IsEmpty).IsTrue();
        await Assert.That(actions).IsEqualTo(1);
        await Assert.That(changes.Count).IsEqualTo(ReportedChanges);
        await Assert.That(changes[^1]).IsSameReferenceAs(registry.Snapshot);
        await Assert.That(registry.CanUndo).IsTrue();
        await Assert.That(registry.Undo()).IsTrue();
        await Assert.That(registry.Snapshot.Bindings[registry.Snapshot.IndexOf(SaveId)].IsChanged).IsTrue();
    }

    /// <summary>Verifies undo with nothing to undo does nothing, and history is bounded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Undo_WithNothingDoesNothing_AndHistoryIsBounded()
    {
        var registry = new KeyBindingRegistry();
        var empty = registry.Undo();
        for (var i = 0; i < ManyChanges; i++)
        {
            _ = registry.Set(UpId, [new(Key.A, (KeyModifiers)(i % AllModifiers))]);
        }

        var undone = 0;
        while (registry.Undo())
        {
            undone++;
        }

        await Assert.That(empty).IsFalse();
        await Assert.That(undone).IsEqualTo(KeptChanges);
    }

    /// <summary>Verifies the host's default file sets standard chords and defines actions, and a person's overrides win and only differences are saved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layers_UserOverridesWin_OverTheHostsDefaultFile()
    {
        var registry = new KeyBindingRegistry();
        var defaults = """
            { "version": 1, "bindings": [
              { "action": "file.save", "label": "Save", "category": "File", "description": "Saves.", "chords": ["Ctrl+S"] },
              { "action": "controls.up", "chords": ["Ctrl+K"] } ] }
            """u8;
        var overrides = """{ "version": 1, "bindings": [ { "action": "file.save", "chords": ["Ctrl+Shift+S"] }, { "action": "plugin.later", "chords": ["F9"] } ] }"""u8;

        registry.LoadDefaults(defaults);
        var errors = registry.LoadOverrides(overrides);
        var save = registry.Snapshot.Bindings[registry.Snapshot.IndexOf(SaveId)];
        var exported = registry.ExportOverrides();
        registry.Define(KeyAction.ForApp("plugin.later", "Later", "Plugins", Chord("F1")));

        await Assert.That(errors.IsEmpty).IsTrue();
        await Assert.That(save.Action.Category).IsEqualTo("File");
        await Assert.That(string.Join(',', save.Standard.Select(KeyChordText.Write))).IsEqualTo(CtrlS);
        await Assert.That(Chords(registry, SaveId)).IsEqualTo("Ctrl+Shift+S");
        await Assert.That(Chords(registry, UpId)).IsEqualTo(CtrlK);
        await Assert.That(Translated(registry.Snapshot, CtrlK)).IsEqualTo("Up");
        await Assert.That(exported.Entries.Length).IsEqualTo(Two);
        await Assert.That(registry.Snapshot.Pending.IsEmpty).IsTrue();
        await Assert.That(Chords(registry, "plugin.later")).IsEqualTo("F9");
    }

    /// <summary>Verifies a lenient load keeps the good entries and names the line and action of a bad one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoadOverrides_SkipsABadEntry_AndNamesIt()
    {
        var registry = new KeyBindingRegistry();
        var file = "{ \"version\": 1,\n \"bindings\": [\n { \"action\": \"controls.up\", \"chords\": [\"Ctrl+K\"] },\n { \"action\": \"controls.down\", \"chords\": [\"Ctrl+Nope\"] } ] }"u8;

        var errors = registry.LoadOverrides(file);
        var missing = await registry.LoadOverridesFileAsync(Path.Combine(Path.GetTempPath(), "missing-hp.key.json"), CancellationToken.None);

        await Assert.That(errors.Length).IsEqualTo(1);
        await Assert.That(errors[0].Line).IsEqualTo(ErrorLine);
        await Assert.That(errors[0].Action).IsEqualTo(DownId);
        await Assert.That(Translated(registry.Snapshot, CtrlK)).IsEqualTo("Up");
        await Assert.That(missing.IsEmpty).IsTrue();
    }

    /// <summary>Verifies the invoke signal fires for a known action only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invoke_SignalsKnownActions()
    {
        var registry = new KeyBindingRegistry();
        registry.Define(Save);
        var seen = new List<string>();
        using var watch = registry.Invoked.SubscribeSafe(binding => seen.Add(binding.Action.Id));

        var known = registry.Invoke(SaveId);
        var unknown = registry.Invoke("nope");
        registry.Invoke(registry.Snapshot.Bindings[0]);
        registry.Dispose();

        await Assert.That(known).IsTrue();
        await Assert.That(unknown).IsFalse();
        await Assert.That(seen.Count).IsEqualTo(Two);
    }

    /// <summary>Verifies categories sort, group and filter the same way everywhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Queries_GroupSortAndFilterByCategory()
    {
        var registry = new KeyBindingRegistry();
        registry.Define([Save, Open, KeyAction.ForApp("misc.none", "Zed", string.Empty, Chord("F2"))]);
        var snapshot = registry.Snapshot;

        var groups = KeyBindingQueries.Groups(snapshot, default);
        var byWords = KeyBindingQueries.Groups(snapshot, new("sAve file", default, string.Empty));
        var byChord = KeyBindingQueries.Groups(snapshot, new(string.Empty, Chord("Ctrl+O"), string.Empty));
        var byCategory = KeyBindingQueries.Groups(snapshot, new(string.Empty, default, "file"));
        var categories = string.Join('|', groups.Select(static g => g.Category));

        await Assert.That(groups[^1].Category).IsEmpty();
        await Assert.That(categories).Contains("|File|");
        await Assert.That(categories).StartsWith("Choosing|");
        await Assert.That(string.Join(',', groups.First(static g => g.Category == "File").Bindings.Select(static b => b.Action.Label))).IsEqualTo("Open,Save");
        await Assert.That(byWords.Single().Bindings.Single().Action.Id).IsEqualTo(SaveId);
        await Assert.That(byChord.Single().Bindings.Single().Action.Id).IsEqualTo(OpenId);
        await Assert.That(byCategory.Single().Bindings.Length).IsEqualTo(Two);
        await Assert.That(new KeyBindingFilter(" ", default, string.Empty).IsEmpty).IsTrue();
    }

    /// <summary>Verifies keys rebound at run time reach a real control, a silenced key does nothing, and a host action fires only when no control used the key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Controls_FollowTheHostsKeyBindings()
    {
        var list = new ListView { Items = ["a", "b", "c"] };
        using var driver = new ElementDriver(list, Size, Size);
        var registry = new KeyBindingRegistry();
        registry.Define(KeyAction.ForApp("app.jump", "Jump", "Go", Chord("Ctrl+J")));
        driver.Host.KeyBindings = registry;
        var jumps = 0;
        using var watch = registry.Invoked.SubscribeSafe(_ => jumps++);
        driver.Paint();
        driver.Host.Focus(list);

        _ = driver.Key(Key.Down);
        var before = list.SelectedIndex;
        _ = registry.Set(DownId, [Chord("Ctrl+N")]);
        var silenced = driver.Key(Key.Down);
        var afterSilenced = list.SelectedIndex;
        var moved = driver.Key(Key.N, KeyModifiers.Control);
        var afterMoved = list.SelectedIndex;
        var jumped = driver.Key(Key.J, KeyModifiers.Control);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(silenced).IsFalse();
        await Assert.That(afterSilenced).IsEqualTo(0);
        await Assert.That(moved).IsTrue();
        await Assert.That(afterMoved).IsEqualTo(1);
        await Assert.That(jumped).IsTrue();
        await Assert.That(jumps).IsEqualTo(1);
        await Assert.That(() => driver.Host.KeyBindings = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a field that records a chord sees the keys as pressed, even ones that are rebound, and Escape cancels only when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RecordingField_SeesKeysAsPressed()
    {
        var field = new ShortcutField { CancelsOnEscape = true };
        using var driver = new ElementDriver(field, Size, Size);
        _ = driver.Host.KeyBindings.Set("controls.left", [Chord(CtrlH)]);
        var cancelled = 0;
        using var watch = field.Cancelled.SubscribeSafe(_ => cancelled++);
        driver.Paint();
        driver.Host.Focus(field);

        _ = driver.Key(Key.Left);
        var recorded = field.Shortcut;
        var escape = driver.Key(Key.Escape);
        field.CancelsOnEscape = false;
        var plain = field.Cancel();
        field.CancelsOnEscape = true;
        field.IsEnabled = false;
        var disabled = field.Cancel();

        await Assert.That(disabled).IsFalse();
        await Assert.That(recorded).IsEqualTo(Chord(Left));
        await Assert.That(escape).IsTrue();
        await Assert.That(cancelled).IsEqualTo(1);
        await Assert.That(plain).IsFalse();
    }

    /// <summary>Verifies a menu item that names an action shows and answers to the action's current chords.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItem_FollowsItsActionsChords()
    {
        var clicks = 0;
        MenuItem save = new() { Text = "Save", ActionId = SaveId, ShortcutKey = Key.Y, ShortcutModifiers = KeyModifiers.Control };
        using var watch = save.Clicked.SubscribeSafe(_ => clicks++);
        MenuItem file = new() { Text = "File" };
        file.Add(save);
        var bar = new MenuBar();
        bar.Add(file);
        using var driver = new ElementDriver(bar, Size, Size);
        driver.Host.KeyBindings.Define(Save);
        driver.Paint();

        var label = ElementMenus.ShortcutOf(driver.Host, save);
        var viaAction = driver.Key(Key.S, KeyModifiers.Control);
        _ = driver.Host.KeyBindings.Set(SaveId, [Chord("Ctrl+W")]);
        var oldKey = driver.Key(Key.S, KeyModifiers.Control);
        var newKey = driver.Key(Key.W, KeyModifiers.Control);
        MenuItem plain = new() { Text = "Plain", ShortcutKey = Key.Y, ShortcutModifiers = KeyModifiers.Control };
        MenuItem blank = new();

        await Assert.That(label).IsEqualTo(ShortcutLabels.Label(driver.Host.Conventions, Key.S, KeyModifiers.Control));
        await Assert.That(viaAction).IsTrue();
        await Assert.That(oldKey).IsFalse();
        await Assert.That(newKey).IsTrue();
        await Assert.That(clicks).IsEqualTo(Two);
        await Assert.That(ElementKeyBindings.ShortcutOf(driver.Host, plain)).IsEqualTo(Chord("Ctrl+Y"));
        await Assert.That(ElementKeyBindings.ShortcutOf(driver.Host, blank).IsEmpty).IsTrue();
        await Assert.That(ElementKeyBindings.Matches(driver.Host, blank, Chord("Ctrl+Y"))).IsFalse();
    }
}
