// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using static HyperPresentation.Controls.Tests.KeyBindings.EditorRig;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks the key binding editor shows every action under its category, searches by name and by keys, records keys, explains a clash and undoes.</summary>
public sealed class KeyBindingEditorTests
{
    /// <summary>The name of the button that records a new chord for Save.</summary>
    private const string ChangeSave = "Change Save";

    /// <summary>What the count line starts with.</summary>
    private const string Showing = "Showing";

    /// <summary>The text of the button that resets Save.</summary>
    private const string ResetSave = "Reset Save";

    /// <summary>The chord Control and S.</summary>
    private const string CtrlS = "Ctrl+S";

    /// <summary>The chord Control and O.</summary>
    private const string CtrlO = "Ctrl+O";

    /// <summary>The chord Control and W.</summary>
    private const string CtrlW = "Ctrl+W";

    /// <summary>The number of control commands under Moving.</summary>
    private const int MovingCommands = 12;

    /// <summary>The number of characters of the word "zoom".</summary>
    private const int ZoomLength = 4;

    /// <summary>Verifies the editor lists every action under its host category and every control command, with the keys written as words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Editor_ListsEveryActionUnderItsCategory()
    {
        using var rig = new EditorRig();
        var headers = Collect<Expander>(rig.Editor).ConvertAll(static e => e.Header);
        var texts = Texts(rig.Editor);

        await Assert.That(headers).Contains("File (2)");
        await Assert.That(headers).Contains("View (1)");
        await Assert.That(headers).Contains($"{ControlKeyActions.Moving} ({MovingCommands})");
        await Assert.That(texts).Contains("Ctrl + S");
        await Assert.That(texts).Contains("Default: Ctrl + S. Saves the document.");
        await Assert.That(texts).Contains("Ctrl + Shift + Z");
        await Assert.That(FindSentence(rig.Editor, static t => t.StartsWith("Showing all", StringComparison.Ordinal))).IsNotNull();
        await Assert.That(Find<Button>(rig.Editor, static b => b.Text == ChangeSave)).IsNotNull();
        await Assert.That(Find<Button>(rig.Editor, static b => b.Text == ResetSave)!.IsEnabled).IsFalse();
        await Assert.That(Find<Button>(rig.Editor, static b => b.Text == "Undo last change")!.IsEnabled).IsFalse();
    }

    /// <summary>Verifies a search by words, and by the keys remembered, shows only what matches and opens its category.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Search_ByWordsAndByKeys_ShowsOnlyMatches()
    {
        using var rig = new EditorRig();
        var search = Find<TextField>(rig.Editor, static _ => true)!;
        var finder = Find<ShortcutField>(rig.Editor, static f => !f.CancelsOnEscape)!;

        search.Edit("zoom", ZoomLength);
        var byWords = Counted(rig);
        var view = Collect<Expander>(rig.Editor).Find(static e => e.Header.StartsWith("View", StringComparison.Ordinal))!;
        var file = Collect<Expander>(rig.Editor).Find(static e => e.Header.StartsWith("File", StringComparison.Ordinal));
        var viewOpen = view.IsExpanded;
        var fileHidden = file is null || !file.IsVisible;
        search.Edit(string.Empty, 0);
        finder.Record(Chord(CtrlO));
        var byKeys = Counted(rig);
        Find<Button>(rig.Editor, static b => b.Text == "Clear search")!.Click();
        var cleared = Counted(rig);

        await Assert.That(byWords).IsEqualTo(Expected(rig, new("zoom", default, string.Empty)));
        await Assert.That(byWords).DoesNotContain("all");
        await Assert.That(viewOpen).IsTrue();
        await Assert.That(fileHidden).IsTrue();
        await Assert.That(byKeys).IsEqualTo(Expected(rig, new(string.Empty, Chord(CtrlO), string.Empty)));
        await Assert.That(byKeys).DoesNotContain("all");
        await Assert.That(cleared).StartsWith($"{Showing} all ");
        await Assert.That(finder.Shortcut.IsEmpty).IsTrue();
        await Assert.That(search.Text.Length).IsLessThan(ZoomLength);
    }

    /// <summary>Verifies Change records the next chord, Escape cancels, and Backspace removes the key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_RecordsTheNextChord_EscapeCancels_BackspaceClears()
    {
        using var rig = new EditorRig();
        var change = Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!;
        var recorder = Find<ShortcutField>(rig.Editor, static f => f.CancelsOnEscape)!;

        change.Click();
        var focused = rig.Driver.Host.Focused;
        _ = rig.Driver.Key(Key.Escape);
        var afterEscape = Chords(rig.Registry, SaveId);
        change.Click();
        _ = rig.Driver.Key(Key.W, KeyModifiers.Control);
        var now = Chords(rig.Registry, SaveId);
        var status = rig.Status();
        change.Click();
        _ = rig.Driver.Key(Key.Back);

        await Assert.That(focused).IsSameReferenceAs(recorder);
        await Assert.That(afterEscape).IsEqualTo(CtrlS);
        await Assert.That(now).IsEqualTo(CtrlW);
        await Assert.That(status).IsEqualTo("Save is now Ctrl + W.");
        await Assert.That(Chords(rig.Registry, SaveId)).IsEmpty();
        await Assert.That(rig.Status()).IsEqualTo("Save has no key now.");
    }

    /// <summary>Verifies a clash is explained in words, and one button takes the keys while another keeps things as they were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clash_IsExplained_AndFixedInOneStep()
    {
        using var rig = new EditorRig();
        var change = Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!;

        change.Click();
        _ = rig.Driver.Key(Key.O, KeyModifiers.Control);
        var explained = FindSentence(rig.Editor, static t => t.Contains("already used by Open", StringComparison.Ordinal))!;
        var use = Find<Button>(rig.Editor, static b => b.Text == "Use Ctrl + O for Save")!;
        var keep = Find<Button>(rig.Editor, static b => b.Text == "Keep Open")!;
        var unchanged = Chords(rig.Registry, SaveId);
        var focused = rig.Driver.Host.Focused;
        keep.Click();
        var afterKeep = Chords(rig.Registry, SaveId);
        change.Click();
        _ = rig.Driver.Key(Key.O, KeyModifiers.Control);
        use.Click();

        await Assert.That(explained.PlainText).Contains("Use it for Save instead");
        await Assert.That(unchanged).IsEqualTo(CtrlS);
        await Assert.That(afterKeep).IsEqualTo(CtrlS);
        await Assert.That(focused).IsSameReferenceAs(use);
        await Assert.That(Chords(rig.Registry, SaveId)).IsEqualTo(CtrlO);
        await Assert.That(Chords(rig.Registry, OpenId)).IsEmpty();
        await Assert.That(rig.Status()).IsEqualTo("Save now uses Ctrl + O. Open has no key for it.");
        await Assert.That(Texts(rig.Editor)).Contains("Changed. The default is Ctrl + S. Saves the document.");
    }

    /// <summary>Verifies reset, reset all and undo, and that a typing key gets a plain warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResetAndUndo_TakeChangesBack()
    {
        using var rig = new EditorRig();
        _ = rig.Registry.Set(SaveId, [Chord(CtrlW)]);
        _ = rig.Registry.Set(OpenId, [Chord("Ctrl+P")]);
        var resetSave = Find<Button>(rig.Editor, static b => b.Text == ResetSave)!;
        var undo = Find<Button>(rig.Editor, static b => b.Text == "Undo last change")!;
        var resetAll = Find<Button>(rig.Editor, static b => b.Text == "Reset all shortcuts")!;
        var enabled = resetSave.IsEnabled && undo.IsEnabled && resetAll.IsEnabled;

        resetSave.Click();
        var oneStatus = rig.Status();
        resetAll.Click();
        var allStatus = rig.Status();
        undo.Click();
        var undoStatus = rig.Status();
        while (undo.IsEnabled)
        {
            undo.Click();
        }

        undo.Click();
        var none = rig.Status();
        Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!.Click();
        _ = rig.Driver.Key(Key.J, KeyModifiers.None);

        await Assert.That(enabled).IsTrue();
        await Assert.That(oneStatus).IsEqualTo("Save is back to its default, Ctrl + S.");
        await Assert.That(allStatus).IsNotEmpty();
        await Assert.That(undoStatus).IsNotEmpty();
        await Assert.That(none).IsNotEmpty();
        await Assert.That(rig.Status()).Contains("also types text");
    }

    /// <summary>Verifies the editor follows actions defined later, swaps registries and lets go of the old one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Editor_FollowsTheRegistry()
    {
        using var rig = new EditorRig();
        using KeyBindingRegistry other = new();
        rig.Registry.Define(KeyAction.ForApp("edit.cut", "Cut line", string.Empty, Chord("Ctrl+Shift+X")));
        var uncategorised = Collect<Expander>(rig.Editor).ConvertAll(static e => e.Header).Contains("Other (1)");
        rig.Editor.Registry = other;
        var swapped = Collect<Expander>(rig.Editor).ConvertAll(static e => e.Header).Contains("File (2)");
        rig.Editor.Registry = null;
        var emptied = Collect<Expander>(rig.Editor).Count;
        rig.Editor.Registry = rig.Registry;
        rig.Editor.Registry = rig.Registry;

        await Assert.That(uncategorised).IsTrue();
        await Assert.That(swapped).IsFalse();
        await Assert.That(emptied).IsEqualTo(0);
        await Assert.That(rig.Editor.Registry).IsSameReferenceAs(rig.Registry);
        await Assert.That(Collect<Button>(rig.Editor).Exists(static b => b.Text == "Change Cut line")).IsTrue();
    }

    /// <summary>Verifies every control has a name a reader speaks, and a category keeps open when an action is added to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Controls_HaveReaderNames_AndExpandersKeepTheirState()
    {
        using var rig = new EditorRig();
        var file = Collect<Expander>(rig.Editor).Find(static e => e.Header.StartsWith("File", StringComparison.Ordinal))!;
        file.Expand(true);
        rig.Registry.Define(KeyAction.ForApp("file.close", "Close", "File", Chord(CtrlW)));
        var reopened = Collect<Expander>(rig.Editor).Find(static e => e.Header.StartsWith("File", StringComparison.Ordinal))!;

        await Assert.That(reopened.IsExpanded).IsTrue();
        await Assert.That(reopened.Header).IsEqualTo("File (3)");
        await Assert.That(Collect<TextField>(rig.Editor).TrueForAll(static f => f.Placeholder.Length > 0)).IsTrue();
        await Assert.That(Collect<ShortcutField>(rig.Editor).TrueForAll(static f => f.Text.Length > 0)).IsTrue();
        await Assert.That(Collect<Button>(rig.Editor).TrueForAll(static b => b.Text.Length > 0)).IsTrue();
    }

    /// <summary>Verifies a sentence with the characters that mark up text in a wrapping label shows exactly as written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plain_ShowsMarkupCharactersAsWritten()
    {
        const string Sentence = @"Use *bold*, `code`, [a link](x) and a \ slash.";
        const string Starless = @"Use `code`, [a link](x) and a \ slash.";

        await Assert.That(RichMarkup.PlainOf(RichMarkup.Parse(KeyBindingEditorText.Plain(Sentence)))).IsEqualTo(Sentence);
        await Assert.That(RichMarkup.PlainOf(RichMarkup.Parse(KeyBindingEditorText.Strong(Sentence)))).IsEqualTo(Sentence);
        await Assert.That(RichMarkup.PlainOf(RichMarkup.Parse(KeyBindingEditorText.Strong(Starless)))).IsEqualTo(Starless);
        await Assert.That(RichMarkup.Parse(KeyBindingEditorText.Strong(Starless))[0].Kind).IsEqualTo(RichRunKind.Strong);
    }

    /// <summary>Gets the count line an editor should show for a filter, worked out from the registry and not from the editor.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="filter">The filter.</param>
    /// <returns>The line.</returns>
    private static string Expected(EditorRig rig, KeyBindingFilter filter)
    {
        var snapshot = rig.Registry.Snapshot;
        var shown = 0;
        foreach (var group in KeyBindingQueries.Groups(snapshot, filter))
        {
            shown += group.Bindings.Length;
        }

        return $"{Showing} {shown} of {snapshot.Bindings.Length} actions.";
    }

    /// <summary>Gets the count line of an editor.</summary>
    /// <param name="rig">The rig.</param>
    /// <returns>The line.</returns>
    private static string Counted(EditorRig rig) => FindSentence(rig.Editor, static t => t.StartsWith(Showing, StringComparison.Ordinal))!.PlainText;
}
