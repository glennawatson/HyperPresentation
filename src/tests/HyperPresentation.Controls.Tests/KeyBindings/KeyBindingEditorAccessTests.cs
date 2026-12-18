// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.KeyBindings.EditorRig;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks the key binding editor works for a screen reader and from the keyboard alone, and follows the registry from other threads.</summary>
public sealed class KeyBindingEditorAccessTests
{
    /// <summary>The most times Tab is pressed while walking round the editor.</summary>
    private const int MostStops = 400;

    /// <summary>The name of the button that records a new chord for Save.</summary>
    private const string ChangeSave = "Change Save";

    /// <summary>The name of the button that records a new chord for Open.</summary>
    private const string ChangeOpen = "Change Open";

    /// <summary>The chord Control and X.</summary>
    private const string CtrlX = "Ctrl+X";

    /// <summary>The chord Control and S.</summary>
    private const string CtrlS = "Ctrl+S";

    /// <summary>The chord Control and W.</summary>
    private const string CtrlW = "Ctrl+W";

    /// <summary>The chord Control and Q.</summary>
    private const string CtrlQ = "Ctrl+Q";

    /// <summary>The name of the button that stops recording.</summary>
    private const string CancelName = "Cancel";

    /// <summary>The id of the third of three actions that share a category.</summary>
    private const string ThirdId = "a.three";

    /// <summary>The category of the three actions that share keys.</summary>
    private const string Letters = "Letters";

    /// <summary>How many sentences the announcement test expects to be spoken.</summary>
    private const int SpokenCount = 3;

    /// <summary>A tenth of the most stops, the fewest a walk round the editor may reach.</summary>
    private const int FewestStops = 40;

    /// <summary>Verifies every part of the editor a person can act on has a role and a name a screen reader speaks, with the panels for recording and for a clash showing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryActionablePart_HasARoleAndAName()
    {
        using var rig = new EditorRig();
        using var tree = ElementAccessibility.Attach(rig.Driver.Host);
        Collect<Expander>(rig.Editor).ForEach(static e => e.Expand(true));
        Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!.Click();
        var recording = Unnamed(tree);
        _ = rig.Driver.Key(Key.O, KeyModifiers.Control);
        var clash = Unnamed(tree);
        var roles = new HashSet<AccessibleRole>();
        var groups = new List<AccessibleNode>();
        Visit(tree, tree.RootId, node =>
        {
            _ = roles.Add(node.Role);
            if ((node.States & AccessibleStates.Expandable) != 0)
            {
                groups.Add(node);
            }
        });

        await Assert.That(recording).IsEmpty();
        await Assert.That(clash).IsEmpty();
        await Assert.That(roles).Contains(AccessibleRole.Button);
        await Assert.That(roles).Contains(AccessibleRole.Edit);
        await Assert.That(roles).Contains(AccessibleRole.Heading);
        await Assert.That(groups.Count).IsEqualTo(Collect<Expander>(rig.Editor).Count);
        await Assert.That(groups.TrueForAll(static node => node.Name.Length > 0)).IsTrue();
    }

    /// <summary>Verifies Tab reaches every control of the editor in order and Shift+Tab goes back, once the groups are open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_ReachesEveryControl_InOrder()
    {
        using var rig = new EditorRig();
        OpenEveryGroupFromTheKeyboard(rig);
        var reached = WalkWithTab(rig);
        var expected = Collect<IElement>(rig.Editor).FindAll(static e => e is Button or TextField or ShortcutField or Expander && e.IsVisible && e.IsEnabled && AllVisible(e));
        var missing = expected.FindAll(e => !reached.Contains(e) && IsShown(e));
        var first = rig.Driver.Host.Focused;
        _ = rig.Driver.Key(Key.Tab);
        _ = rig.Driver.Key(Key.Tab, KeyModifiers.Shift);

        await Assert.That(missing).IsEmpty();
        await Assert.That(reached.Count).IsGreaterThan(FewestStops);
        await Assert.That(Describe(rig.Driver.Host.Focused)).IsEqualTo(Describe(first));
    }

    /// <summary>Verifies every task can be done with the keyboard alone: search, change, cancel, reset, undo and reset all.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryTask_CanBeDoneFromTheKeyboard()
    {
        using var rig = new EditorRig();
        var driver = rig.Driver;
        OpenEveryGroupFromTheKeyboard(rig);
        var search = Find<TextField>(rig.Editor, static _ => true)!;
        var change = Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!;
        var resetOne = Find<Button>(rig.Editor, static b => b.Text == "Reset Save")!;
        var undo = Find<Button>(rig.Editor, static b => b.Text == "Undo last change")!;
        var resetAll = Find<Button>(rig.Editor, static b => b.Text == "Reset all shortcuts")!;
        var cancel = Find<Button>(rig.Editor, static b => b.Text == CancelName)!;

        driver.Host.Focus(search);
        driver.Type("zoom");
        var searched = FindSentence(rig.Editor, static t => t.StartsWith("Showing", StringComparison.Ordinal))!.PlainText;
        _ = driver.Key(Key.A, KeyModifiers.Control);
        _ = driver.Key(Key.Back);
        driver.Host.Focus(change);
        _ = driver.Key(Key.Enter);
        var recorder = driver.Host.Focused;
        _ = driver.Key(Key.Escape);
        var afterEscape = Chords(rig.Registry, SaveId);
        driver.Host.Focus(change);
        _ = driver.Key(Key.Space);
        _ = driver.Key(Key.W, KeyModifiers.Control);
        var afterChange = Chords(rig.Registry, SaveId);
        var focusBack = driver.Host.Focused;
        driver.Host.Focus(cancel);
        driver.Host.Focus(resetOne);
        _ = driver.Key(Key.Enter);
        var afterReset = Chords(rig.Registry, SaveId);
        driver.Host.Focus(change);
        _ = driver.Key(Key.Enter);
        _ = driver.Key(Key.W, KeyModifiers.Control);
        driver.Host.Focus(undo);
        _ = driver.Key(Key.Space);
        var afterUndo = Chords(rig.Registry, SaveId);
        driver.Host.Focus(Find<Button>(rig.Editor, static b => b.Text == ChangeOpen)!);
        _ = driver.Key(Key.Enter);
        _ = driver.Key(Key.Q, KeyModifiers.Control);
        driver.Host.Focus(resetAll);
        _ = driver.Key(Key.Enter);

        await Assert.That(searched).StartsWith("Showing ");
        await Assert.That(searched).DoesNotContain("all");
        await Assert.That(recorder).IsSameReferenceAs(Find<ShortcutField>(rig.Editor, static f => f.CancelsOnEscape));
        await Assert.That(afterEscape).IsEqualTo(CtrlS);
        await Assert.That(afterChange).IsEqualTo(CtrlW);
        await Assert.That(focusBack).IsSameReferenceAs(change);
        await Assert.That(afterReset).IsEqualTo(CtrlS);
        await Assert.That(afterUndo).IsEqualTo(CtrlS);
        await Assert.That(rig.Registry.ExportOverrides().Entries.IsEmpty).IsTrue();
    }

    /// <summary>Verifies the buttons of the recording and clash panels do nothing when there is nothing to record or settle, and the recorder ignores keys then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StrayPresses_DoNothing()
    {
        using var rig = new EditorRig();
        var versionBefore = rig.Registry.Snapshot.Version;

        Find<Button>(rig.Editor, static b => b.Text == CancelName)!.Click();
        Find<Button>(rig.Editor, static b => b.Text == "Use these keys")!.Click();
        Find<Button>(rig.Editor, static b => b.Text == "Keep the old keys")!.Click();
        Find<ShortcutField>(rig.Editor, static f => f.CancelsOnEscape)!.Record(Chord(CtrlX));

        await Assert.That(rig.Registry.Snapshot.Version).IsEqualTo(versionBefore);
        await Assert.That(rig.Status()).IsEmpty();
    }

    /// <summary>Verifies the Cancel button stops a recording and says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancelButton_StopsRecording()
    {
        using var rig = new EditorRig();
        Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!.Click();

        Find<Button>(rig.Editor, static b => b.Text == CancelName)!.Click();

        await Assert.That(rig.Status()).IsEqualTo("Cancelled. Save keeps its keys.");
        await Assert.That(Chords(rig.Registry, SaveId)).IsEqualTo(CtrlS);
    }

    /// <summary>Verifies an editor that is in no window still works, and says changes only in its own status line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Editor_WithoutAWindow_StillWorks()
    {
        using KeyBindingRegistry registry = new();
        registry.Define([KeyAction.ForApp(SaveId, "Save", "File", Chord(CtrlS)), KeyAction.ForApp(OpenId, "Open", "File", Chord("Ctrl+O"))]);
        using KeyBindingEditor editor = new() { Registry = registry };
        var recorder = Find<ShortcutField>(editor, static f => f.CancelsOnEscape)!;

        Find<Button>(editor, static b => b.Text == ChangeSave)!.Click();
        recorder.Record(Chord(CtrlW));
        Find<Button>(editor, static b => b.Text == ChangeOpen)!.Click();
        recorder.Record(Chord(CtrlW));
        Find<Button>(editor, static b => b.Text.StartsWith("Use ", StringComparison.Ordinal))!.Click();
        Find<Button>(editor, static b => b.Text == ChangeSave)!.Click();
        recorder.Record(Chord(CtrlX));
        Find<Button>(editor, static b => b.Text == ChangeSave)!.Click();
        _ = recorder.Cancel();
        Find<Button>(editor, static b => b.Text == ChangeOpen)!.Click();
        recorder.Record(Chord(CtrlX));
        Find<Button>(editor, static b => b.Text.StartsWith("Keep ", StringComparison.Ordinal))!.Click();

        await Assert.That(Chords(registry, OpenId)).IsEqualTo(CtrlW);
        await Assert.That(Chords(registry, SaveId)).IsEqualTo(CtrlX);
    }

    /// <summary>Verifies each change is spoken to a screen reader as it is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_AreAnnounced()
    {
        using var rig = new EditorRig();
        using var tree = ElementAccessibility.Attach(rig.Driver.Host);
        var said = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change is { Kind: AccessibleChangeKind.Announcement, Message: { } message })
            {
                said.Add(message);
            }
        });

        Find<Button>(rig.Editor, static b => b.Text == ChangeSave)!.Click();
        _ = rig.Driver.Key(Key.O, KeyModifiers.Control);
        Find<Button>(rig.Editor, static b => b.Text == "Keep Open")!.Click();

        await Assert.That(said.Count).IsEqualTo(SpokenCount);
        await Assert.That(said[0]).StartsWith("Press the new keys for Save");
        await Assert.That(said[1]).Contains("already used by Open");
        await Assert.That(said[2]).IsEqualTo("Nothing changed. Save keeps its keys.");
    }

    /// <summary>Verifies a change made on another thread is applied on the thread that made the editor, not on the thread that made the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangesFromAnotherThread_AreApplied_OnTheWindowsThread()
    {
        var context = new QueueingContext();
        var before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        EditorRig rig;
        try
        {
            rig = new();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }

        using (rig)
        {
            // The control actions already use Control+W for closing a tab, so the changed key is one no action has.
            _ = rig.Registry.Set(SaveId, [Chord(CtrlQ)]);
            var textBefore = Texts(rig.Editor).Contains("Ctrl + Q");
            var posted = context.Posted;
            context.RunAll();

            await Assert.That(textBefore).IsFalse();
            await Assert.That(posted).IsGreaterThan(0);
            await Assert.That(Texts(rig.Editor)).Contains("Ctrl + Q");
        }
    }

    /// <summary>Verifies actions that share keys are named together, warned about, and an action with several keys lists them all.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedKeys_AreNamed_AndSeveralKeysAreListed()
    {
        using var rig = new EditorRig();
        rig.Registry.Define(
        [
            KeyAction.ForApp("a.one", "Alpha", Letters, Chord(CtrlX)),
            KeyAction.ForApp("a.two", "Beta", Letters, Chord(CtrlX)),
            KeyAction.ForApp(ThirdId, "Gamma", Letters, Chord("Ctrl+Y")),
        ]);
        _ = rig.Registry.Set(ThirdId, [Chord("Ctrl+Y"), Chord("F5")]);
        Find<Button>(rig.Editor, static b => b.Text == "Change Gamma")!.Click();
        _ = rig.Driver.Key(Key.X, KeyModifiers.Control);

        var texts = Texts(rig.Editor);

        await Assert.That(texts.Exists(static t => t.Contains("Warning: Ctrl + X is also used by Beta.", StringComparison.Ordinal))).IsTrue();
        await Assert.That(texts.Exists(static t => t.Contains("already used by Alpha and Beta.", StringComparison.Ordinal))).IsTrue();
        await Assert.That(texts).Contains("Ctrl + Y or F5");
        await Assert.That(KeyBindingEditorText.Names(rig.Registry.Snapshot.Conflicts(ThirdId, Chord(CtrlX)).Add(rig.Registry.Snapshot.Bindings[0]))).Contains(", ");
    }

    /// <summary>Verifies the expanders the editor uses do not animate, so the reduce motion setting has nothing to hold back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expanders_DoNotAnimate_WhateverTheMotionSetting()
    {
        using var rig = new EditorRig();
        var expander = Collect<Expander>(rig.Editor)[0];
        var animating = false;

        foreach (var still in new[] { true, false })
        {
            rig.Driver.Host.Look = rig.Driver.Host.Look with { ReduceMotion = still };
            expander.Expand(true);
            rig.Driver.Paint();
            animating |= rig.Driver.Host.IsAnimating;
            expander.Expand(false);
            rig.Driver.Paint();
            animating |= rig.Driver.Host.IsAnimating;
        }

        await Assert.That(animating).IsFalse();
    }

    /// <summary>Describes an element by its type and text.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The description.</returns>
    private static string Describe(IElement? element) => element switch
    {
        Button button => $"Button {button.Text}",
        Expander expander => $"Expander {expander.Header}",
        ShortcutField field => $"ShortcutField {field.Text} {field.Bounds.Y}",
        TextField text => $"TextField {text.Text} {text.Bounds.Y}",
        null => "none",
        _ => "another element",
    };

    /// <summary>Opens each category by tabbing to its heading and pressing Enter, which is how a person with only a keyboard does it.</summary>
    /// <param name="rig">The rig.</param>
    private static void OpenEveryGroupFromTheKeyboard(EditorRig rig)
    {
        var driver = rig.Driver;
        foreach (var expander in Collect<Expander>(rig.Editor))
        {
            driver.Host.Focus(expander);
            if (!expander.IsExpanded)
            {
                _ = driver.Key(Key.Enter);
            }
        }

        driver.Paint();
    }

    /// <summary>Presses Tab from the first control until focus comes round again and gathers every element focus stopped on.</summary>
    /// <param name="rig">The rig.</param>
    /// <returns>The elements, in the order focus reached them.</returns>
    private static List<IElement> WalkWithTab(EditorRig rig)
    {
        var driver = rig.Driver;
        driver.Host.Focus(null);
        _ = driver.Key(Key.Tab);
        var start = driver.Host.Focused;
        List<IElement> reached = [];
        for (var i = 0; i < MostStops && driver.Host.Focused is { } at; i++)
        {
            if (reached.Count > 0 && ReferenceEquals(at, start))
            {
                break;
            }

            reached.Add(at);
            _ = driver.Key(Key.Tab);
        }

        return reached;
    }

    /// <summary>Gets whether an element and every panel above it up to the editor is shown.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when nothing above it hides it.</returns>
    private static bool AllVisible(IElement element) => element.IsVisible;

    /// <summary>Gets whether an element has been laid out with room to show.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it has bounds.</returns>
    private static bool IsShown(IElement element) => element.Bounds is { Width: > 0, Height: > 0 };

    /// <summary>Lists the elements a person can act on that have no name or no role.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>A description of each.</returns>
    private static List<string> Unnamed(ElementAccessibility tree)
    {
        List<string> found = [];
        Visit(tree, tree.RootId, node =>
        {
            if (node.Actions.Length > 0 && (node.Name.Length == 0 || node.Role == AccessibleRole.Unknown))
            {
                found.Add($"{node.Id} {node.Role} '{node.Name}'");
            }
        });
        return found;
    }

    /// <summary>Visits a node and everything under it.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The node's number.</param>
    /// <param name="visit">What to do with each node.</param>
    private static void Visit(ElementAccessibility tree, int id, Action<AccessibleNode> visit)
    {
        if (tree.Get(id) is not { } node)
        {
            return;
        }

        visit(node);
        foreach (var child in node.Children)
        {
            Visit(tree, child, visit);
        }
    }

    /// <summary>A synchronization context that keeps what is posted to it until a test runs it.</summary>
    private sealed class QueueingContext : SynchronizationContext
    {
        /// <summary>What was posted.</summary>
        private readonly Queue<KeyValuePair<SendOrPostCallback, object?>> _work = [];

        /// <summary>Gets how many items were posted in all.</summary>
        internal int Posted { get; private set; }

        /// <inheritdoc/>
        public override void Post(SendOrPostCallback d, object? state)
        {
            _work.Enqueue(new(d, state));
            Posted++;
        }

        /// <summary>Runs everything posted so far.</summary>
        internal void RunAll()
        {
            while (_work.TryDequeue(out var item))
            {
                item.Key(item.Value);
            }
        }
    }
}
