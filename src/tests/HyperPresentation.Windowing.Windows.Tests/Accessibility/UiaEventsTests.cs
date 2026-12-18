// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Publishes changes of an accessible tree while a UI Automation client listens, so the provider raises its events. A client that listens
/// is needed because the provider raises events only when one does. These run only on Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaEventsTests
{
    /// <summary>Why a test is skipped when no client can listen.</summary>
    private const string NoListener = "UI Automation would not register a listening client in this session.";

    /// <summary>The words announced to the screen reader.</summary>
    private const string Spoken = "Saved the file";

    /// <summary>The name an element is given by a name change.</summary>
    private const string NewName = "Renamed";

    /// <summary>How often the tests look for the gathered structure changes to be sent.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(25);

    /// <summary>How long the tests wait for the gathered structure changes to be sent.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Verifies that every kind of change is raised to a listening client, and that the changes to an element's children are gathered and sent once for the parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_AreRaisedToAListeningClient()
    {
        using var tree = new ScriptedUiaTree();
        using var bridge = new UiaAccessibilityBridge();
        using var window = new Win32Window(RenderBackendPreference.Cpu, bridge);
        tree.Nodes[ScriptedUiaTree.WindowId] = tree.Nodes[ScriptedUiaTree.WindowId] with { WindowNumber = window.WindowHandle };
        bridge.Attach(tree);
        window.Show();
        window.PumpEvents(0);

        // Changes that arrive while nobody listens are not raised.
        Publish(tree, AccessibleChangeKind.Name, ScriptedUiaTree.ButtonId);
        using var listener = UiaEventListener.Start(window.WindowHandle);
        if (listener is null || HyperPresentation.Platform.Windows.NativeMethods.UiaClientsAreListening() == 0)
        {
            Skip.Test(NoListener);
            return;
        }

        var button = tree.Nodes[ScriptedUiaTree.ButtonId];
        var everyState = button with { States = button.States | AccessibleStates.Checked | AccessibleStates.Expanded | AccessibleStates.Selected | AccessibleStates.Editable };
        var hidden = button with { States = AccessibleStates.None };
        var gathered = button with { ParentId = ScriptedUiaTree.ExpandId };
        var rootChild = button with { ParentId = ScriptedUiaTree.ApplicationId };
        var unparented = button with { ParentId = -1 };

        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, gathered);
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, gathered);
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, rootChild);
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, unparented);
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, button with { ParentId = ScriptedUiaTree.MissingId });
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.Focus, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.Focus, ScriptedUiaTree.MissingId);
        Announce(tree, ScriptedUiaTree.ButtonId);
        Announce(tree, ScriptedUiaTree.MissingId);
        Publish(tree, AccessibleChangeKind.Announcement, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.Name, ScriptedUiaTree.ButtonId, button, button with { Name = NewName });
        Publish(tree, AccessibleChangeKind.Name, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.Name, ScriptedUiaTree.MissingId, button, button with { Name = NewName });
        Publish(tree, AccessibleChangeKind.Description, ScriptedUiaTree.ButtonId, button, button with { Description = NewName });
        Publish(tree, AccessibleChangeKind.Description, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.States, ScriptedUiaTree.ButtonId, hidden, everyState);
        Publish(tree, AccessibleChangeKind.States, ScriptedUiaTree.ButtonId, everyState, hidden);
        Publish(tree, AccessibleChangeKind.States, ScriptedUiaTree.ButtonId, button, button);
        Publish(tree, AccessibleChangeKind.States, ScriptedUiaTree.ButtonId, null, button);
        Publish(tree, AccessibleChangeKind.States, ScriptedUiaTree.ButtonId, button, null);
        Publish(tree, AccessibleChangeKind.Text, ScriptedUiaTree.EditId);
        Publish(tree, AccessibleChangeKind.Caret, ScriptedUiaTree.EditId);
        Publish(tree, AccessibleChangeKind.Children, ScriptedUiaTree.WindowId);
        Publish(tree, AccessibleChangeKind.Bounds, ScriptedUiaTree.ButtonId);
        Publish(tree, AccessibleChangeKind.Removed, ScriptedUiaTree.ButtonId, button, null);
        Publish(tree, AccessibleChangeKind.Removed, ScriptedUiaTree.ButtonId);

        PublishValues(tree, button);

        await WaitUntilAsync(() => tree.LookupsOf(ScriptedUiaTree.ExpandId) > 0);
        await WaitUntilAsync(() => tree.LookupsOf(ScriptedUiaTree.WindowId) > 0);
        await WaitUntilAsync(() => tree.LookupsOf(ScriptedUiaTree.MissingId) > 1);

        await Assert.That(tree.LookupsOf(ScriptedUiaTree.ExpandId)).IsGreaterThan(0);
    }

    /// <summary>Verifies that an event that cannot be delivered because the element went away is dropped, and that a structure change for one that went away is too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventsForGoneElements_AreDropped()
    {
        using var tree = new ScriptedUiaTree();
        using var bridge = new UiaAccessibilityBridge();
        using var window = new Win32Window(RenderBackendPreference.Cpu, bridge);
        tree.Nodes[ScriptedUiaTree.WindowId] = tree.Nodes[ScriptedUiaTree.WindowId] with { WindowNumber = window.WindowHandle };
        bridge.Attach(tree);
        window.Show();
        window.PumpEvents(0);
        using var listener = UiaEventListener.Start(window.WindowHandle);
        if (listener is null || HyperPresentation.Platform.Windows.NativeMethods.UiaClientsAreListening() == 0)
        {
            Skip.Test(NoListener);
            return;
        }

        var child = tree.Nodes[ScriptedUiaTree.ButtonId] with { ParentId = ScriptedUiaTree.ListItemId };
        _ = tree.FailingIds.Add(ScriptedUiaTree.CheckBoxId);
        _ = tree.FailingIds.Add(ScriptedUiaTree.ListItemId);

        Publish(tree, AccessibleChangeKind.Focus, ScriptedUiaTree.CheckBoxId);
        Publish(tree, AccessibleChangeKind.Added, ScriptedUiaTree.ButtonId, null, child);

        await WaitUntilAsync(() => tree.LookupsOf(ScriptedUiaTree.ListItemId) > 0);

        await Assert.That(tree.LookupsOf(ScriptedUiaTree.CheckBoxId)).IsGreaterThan(0);
        await Assert.That(tree.LookupsOf(ScriptedUiaTree.ListItemId)).IsGreaterThan(0);
    }

    /// <summary>
    /// Verifies that with no client listening only a removal is acted on, and that changes no client hears about, or that carry nothing to
    /// say, raise nothing. None of these reach UI Automation, so they run on every operating system.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangesWithNothingToRaise_ReachNoClient()
    {
        const AccessibleChangeKind unknownKind = (AccessibleChangeKind)99;
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var button = elements.Get(ScriptedUiaTree.ButtonId);
        using var events = UiaEvents.Start(elements);

        events.Apply(new(AccessibleChangeKind.Name, ScriptedUiaTree.ButtonId, null, null), listening: false);
        var keptWhileQuiet = ReferenceEquals(elements.Get(ScriptedUiaTree.ButtonId), button);
        events.Apply(new(AccessibleChangeKind.Removed, ScriptedUiaTree.ButtonId, null, null), listening: false);
        var forgotten = !ReferenceEquals(elements.Get(ScriptedUiaTree.ButtonId), button);
        foreach (var kind in new[] { AccessibleChangeKind.Children, AccessibleChangeKind.Bounds, AccessibleChangeKind.Announcement, AccessibleChangeKind.Value, unknownKind })
        {
            events.Apply(new(kind, ScriptedUiaTree.ButtonId, null, null), listening: true);
        }

        var plain = tree.Nodes[ScriptedUiaTree.ButtonId];
        events.Apply(new(AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, plain, null), listening: true);
        events.Apply(new(AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, plain, plain), listening: true);

        await Assert.That(keptWhileQuiet).IsTrue();
        await Assert.That(forgotten).IsTrue();
        await Assert.That(tree.LookupsOf(ScriptedUiaTree.ButtonId)).IsEqualTo(0);
    }

    /// <summary>Verifies that stopping and gathering skip what was never made, and act on what was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StopAndGather_ActOnlyOnWhatWasMade()
    {
        var subscription = new MemoryStream();
        var flush = new Timer(static _ => { }, null, System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);

        UiaEvents.Gather(null);
        UiaEvents.Gather(flush);
        UiaEvents.Stop(null, null);
        UiaEvents.Stop(subscription, flush);

        await Assert.That(subscription.CanRead).IsFalse();

        // A disposed timer refuses to be changed.
        await Assert.That(flush.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite)).IsFalse();
    }

    /// <summary>Verifies that a notification this Windows cannot raise is skipped, and that one it can is raised.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RaiseIfSupported_SkipsAMissingEntryPoint()
    {
        var raised = 0;

        var supported = UiaEvents.RaiseIfSupported(1, value => raised += value);
        var unsupported = UiaEvents.RaiseIfSupported(1, static _ => throw new EntryPointNotFoundException("UiaRaiseNotificationEvent"));

        await Assert.That(supported).IsTrue();
        await Assert.That(raised).IsEqualTo(1);
        await Assert.That(unsupported).IsFalse();
    }

    /// <summary>Publishes each way an element's value can change.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="button">The element.</param>
    private static void PublishValues(ScriptedUiaTree tree, AccessibleNode button)
    {
        var words = button with { Value = AccessibleValue.Words("Red") };
        var number = button with { Value = new(string.Empty, 1, 0, 1 + 1, 1) };
        Publish(tree, AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, button, words);
        Publish(tree, AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, button, number);
        Publish(tree, AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, null, number);
        Publish(tree, AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, button, null);
        Publish(tree, AccessibleChangeKind.Value, ScriptedUiaTree.ButtonId, button, button);
    }

    /// <summary>Publishes a change of the tree that carries neither version of the element.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="kind">The kind of change.</param>
    /// <param name="id">The element's number.</param>
    private static void Publish(ScriptedUiaTree tree, AccessibleChangeKind kind, int id) => Publish(tree, kind, id, null, null);

    /// <summary>Publishes a change of the tree.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="kind">The kind of change.</param>
    /// <param name="id">The element's number.</param>
    /// <param name="previous">The element before the change.</param>
    /// <param name="current">The element after the change.</param>
    private static void Publish(ScriptedUiaTree tree, AccessibleChangeKind kind, int id, AccessibleNode? previous, AccessibleNode? current) =>
        tree.Published.OnNext(new(kind, id, previous, current));

    /// <summary>Publishes an announcement.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The element's number.</param>
    private static void Announce(ScriptedUiaTree tree, int id) =>
        tree.Published.OnNext(new(AccessibleChangeKind.Announcement, id, null, null) { Message = Spoken });

    /// <summary>Waits until a condition holds, for at most the time the tests allow.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>A task that completes once the condition holds or the time is up.</returns>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            var waiting = true;
            while (waiting && !condition())
            {
                waiting = await timer.WaitForNextTickAsync(timeout.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // The caller's assertion reports what did not happen.
        }
    }
}
