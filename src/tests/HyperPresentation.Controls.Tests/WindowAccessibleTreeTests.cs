// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for what a screen reader asks of a window's elements from a thread of its own.</summary>
public sealed class WindowAccessibleTreeTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>The number a reader sets.</summary>
    private const double Level = 40;

    /// <summary>The caret's place a reader asks for.</summary>
    private const int Caret = 2;

    /// <summary>How many requests a reader makes.</summary>
    private const int Requests = 4;

    /// <summary>Verifies that requests from another thread wait for the window thread, and say at once whether the element takes them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_FromAnotherThread_RunOnTheWindowThread()
    {
        var elements = MakeElements();
        using var window = new FakeWindow(Side, Side);
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, elements.Panel, Side, Side);
        using var inner = ElementAccessibility.Attach(host);
        var context = new WindowSynchronizationContext(window);
        var tree = new WindowAccessibleTree(inner, context.Sequencer);
        var presses = 0;
        using var pressing = elements.Button.Clicked.SubscribeSafe(_ => presses++);

        var answers = OnAnotherThread(() => new Answers(
            tree.DoAction(inner.IdOf(elements.Button), 0),
            tree.Focus(inner.IdOf(elements.Field)),
            tree.SetCaret(inner.IdOf(elements.Field), Caret),
            tree.SetValue(inner.IdOf(elements.Slider), Level)));
        var before = new Answers(presses > 0, host.Focused == elements.Field, elements.Field.Composed.Caret == Caret, elements.Slider.Value > 0);
        var ran = context.Drain();

        using (Assert.Multiple())
        {
            await Assert.That(answers).IsEqualTo(new(true, true, true, true));
            await Assert.That(before).IsEqualTo(default);
            await Assert.That(ran).IsEqualTo(Requests);
            await Assert.That(presses).IsEqualTo(1);
            await Assert.That(host.Focused).IsEqualTo(elements.Field);
            await Assert.That(elements.Field.Composed.Caret).IsEqualTo(Caret);
            await Assert.That(elements.Slider.Value).IsEqualTo(Level);
        }
    }

    /// <summary>Verifies that an element that takes no such request, and one that is gone, refuse it without waiting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_AnElementCannotTake_AreRefused()
    {
        var elements = MakeElements();
        using var window = new FakeWindow(Side, Side);
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, elements.Panel, Side, Side);
        using var inner = ElementAccessibility.Attach(host);
        var context = new WindowSynchronizationContext(window);
        var tree = new WindowAccessibleTree(inner, context.Sequencer);

        var label = inner.IdOf(elements.Label);
        var field = inner.IdOf(elements.Field);
        var refused = OnAnotherThread(() => new Answers(tree.DoAction(label, 0), tree.Focus(label), tree.SetCaret(field, int.MaxValue), tree.SetValue(label, Level)));
        var missing = OnAnotherThread(() => new Answers(tree.DoAction(-1, 0), tree.Focus(-1), tree.SetCaret(-1, 0), tree.SetValue(-1, Level)));

        await Assert.That(refused).IsEqualTo(default);
        await Assert.That(missing).IsEqualTo(default);
        await Assert.That(context.Waiting).IsEqualTo(0);
    }

    /// <summary>Verifies that requests on the window thread run at once, and that reading passes through.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Requests_OnTheWindowThread_RunAtOnce()
    {
        var elements = MakeElements();
        using var window = new FakeWindow(Side, Side);
        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, elements.Panel, Side, Side);
        using var inner = ElementAccessibility.Attach(host);
        var tree = new WindowAccessibleTree(inner, new WindowSynchronizationContext(window).Sequencer);
        var presses = 0;
        using var pressing = elements.Button.Clicked.SubscribeSafe(_ => presses++);

        var pressed = tree.DoAction(inner.IdOf(elements.Button), 0);
        var focused = tree.Focus(inner.IdOf(elements.Field));
        var moved = tree.SetCaret(inner.IdOf(elements.Field), Caret);
        var set = tree.SetValue(inner.IdOf(elements.Slider), Level);
        var caret = tree.CaretBoundsOf(inner.IdOf(elements.Label));
        var sameFocus = tree.FocusedId == inner.FocusedId;
        var sameHit = tree.HitTest(-1, -1) == inner.HitTest(-1, -1);
        var root = tree.Get(tree.RootId)!;

        using (Assert.Multiple())
        {
            await Assert.That(new Answers(pressed, focused, moved, set)).IsEqualTo(new(true, true, true, true));
            await Assert.That(presses).IsEqualTo(1);
            await Assert.That(caret).IsNull();
            await Assert.That(sameFocus).IsTrue();
            await Assert.That(sameHit).IsTrue();
            await Assert.That(root.Role).IsEqualTo(AccessibleRole.Application);
            await Assert.That(tree.Changes).IsEqualTo(inner.Changes);
        }
    }

    /// <summary>Makes a panel with one element for each kind of request.</summary>
    /// <returns>The elements.</returns>
    private static Elements MakeElements()
    {
        var elements = new Elements(new(), new() { Text = "Words" }, new() { Text = "Press" }, new() { Text = "words" }, new() { Maximum = Level + Level });
        elements.Panel.Add(elements.Label);
        elements.Panel.Add(elements.Button);
        elements.Panel.Add(elements.Field);
        elements.Panel.Add(elements.Slider);
        return elements;
    }

    /// <summary>Asks on a thread that is not the caller's, and waits for the answer.</summary>
    /// <param name="ask">What is asked.</param>
    /// <returns>The answer.</returns>
    private static Answers OnAnotherThread(Func<Answers> ask)
    {
        var answer = default(Answers);
        var thread = new Thread(() => answer = ask());
        thread.Start();
        thread.Join();
        return answer;
    }

    /// <summary>What a tree answered.</summary>
    /// <param name="Action">Whether the action was taken.</param>
    /// <param name="Focus">Whether the keyboard was.</param>
    /// <param name="Caret">Whether the caret was.</param>
    /// <param name="Value">Whether the number was.</param>
    private readonly record struct Answers(bool Action, bool Focus, bool Caret, bool Value);

    /// <summary>A panel with one element for each kind of request.</summary>
    /// <param name="Panel">The panel.</param>
    /// <param name="Label">The words, which take no request.</param>
    /// <param name="Button">The button.</param>
    /// <param name="Field">The field.</param>
    /// <param name="Slider">The slider.</param>
    private sealed record Elements(Column Panel, Label Label, Button Button, TextField Field, Slider Slider);
}
