// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// A generated pass over every public element: random calls to every public setter and method it can generate arguments for,
/// then random input through a real window drawn on the CPU backend, then a screen reader's questions. The test generator writes the
/// element kinds and their calls, so no element is found, made or called by reflection.
/// </summary>
public sealed class ElementFuzzTests
{
    /// <summary>The fuzzed window's width.</summary>
    private const int Width = 320;

    /// <summary>The fuzzed window's height.</summary>
    private const int Height = 240;

    /// <summary>The most calls in one case.</summary>
    private const int MostCalls = 12;

    /// <summary>The most window events in one case.</summary>
    private const int MostEvents = 30;

    /// <summary>The most children added to a panel.</summary>
    private const int MostChildren = 3;

    /// <summary>The number of events handled between frames.</summary>
    private const int EventsPerFrame = 4;

    /// <summary>How far outside the window a pointer event may land.</summary>
    private const int Margin = 10;

    /// <summary>The largest ordinary event code, past the last key.</summary>
    private const int CodeLimit = 600;

    /// <summary>The parts of a notch a scroll amount is measured in.</summary>
    private const int NotchParts = 60;

    /// <summary>What a screen reader asks.</summary>
    private enum ReaderAsk
    {
        /// <summary>Reads a node.</summary>
        Get = 0,

        /// <summary>Finds the node at a point.</summary>
        HitTest = 1,

        /// <summary>Runs one of a node's actions.</summary>
        DoAction = 2,

        /// <summary>Moves focus to a node.</summary>
        Focus = 3,

        /// <summary>Moves a node's caret.</summary>
        SetCaret = 4,
    }

    /// <summary>Gets window input of every kind, mostly inside the window.</summary>
    private static Gen<WindowEvent> Events { get; } = Gen.Select(
        Gen.OneOf(
            WindowEventKind.KeyDown,
            WindowEventKind.KeyUp,
            WindowEventKind.PointerDown,
            WindowEventKind.PointerUp,
            WindowEventKind.PointerMoved,
            WindowEventKind.Scrolled,
            WindowEventKind.TextInput,
            WindowEventKind.PointerLeft,
            WindowEventKind.None),
        Gen.Int[-Margin, Width + Margin],
        Gen.Int[-Margin, Height + Margin],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, CodeLimit].Select(static code => (uint)code)), (FuzzCounts.Rare, Gen.UInt)),
        FuzzInputs.Modifiers,
        static (kind, x, y, code, held) => new WindowEvent(kind, x, y, kind == WindowEventKind.Scrolled ? Scroll(code) : code, (uint)held));

    /// <summary>Gets what a screen reader asks of the published tree.</summary>
    private static Gen<ReaderStep> ReaderSteps { get; } = Gen.Select(Gen.Enum<ReaderAsk>(), Gen.Int[0, CodeLimit], PropertyValues.Int, static (ask, pick, number) => new ReaderStep(ask, pick, number));

    /// <summary>Gets one random case.</summary>
    private static Gen<ElementCase> Cases { get; } = Gen.OneOf(ElementKindCatalogue.All).SelectMany(static kind => Gen.Select(
        kind.Calls.Array[0, MostCalls],
        Gen.OneOf(ElementKindCatalogue.All).Array[0, MostChildren],
        Events.Array[0, MostEvents],
        ReaderSteps.Array[0, MostEvents],
        Gen.Bool,
        (calls, children, events, reader, bridge) => new ElementCase(kind, calls, children, events, reader, bridge)));

    /// <summary>Gets every element kind, with and without a screen reader bridge, one test case each.</summary>
    /// <returns>The kinds and whether the window publishes to screen readers.</returns>
    public static IEnumerable<Func<ElementSweep>> EveryElementKind()
    {
        foreach (var kind in ElementKindCatalogue.All)
        {
            yield return () => new(kind.Name, true);
            yield return () => new(kind.Name, false);
        }
    }

    /// <summary>Verifies that any public element, after any public calls, handles any input and any screen reader question without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyElement_AfterAnyCalls_HandlesInputAndDraws()
    {
        Cases.Sample(Run, iter: FuzzCounts.CostlyIterations, threads: 1);

        await Assert.That(ElementKindCatalogue.All.Length).IsGreaterThan(MostEvents);
    }

    /// <summary>Verifies that every public member's parameter types are known to the generator, so no public member is left unfuzzed by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPublicMember_HasAGenerator() => await Assert.That(ElementKindCatalogue.Ungenerated).IsEmpty();

    /// <summary>Verifies that an element takes every edge value through every public member, drawing after each call, then handles a script of every kind of input.</summary>
    /// <param name="sweep">The element kind, and whether the window publishes the tree to screen readers.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(EveryElementKind))]
    public async Task EveryMember_TakesEveryEdgeValue(ElementSweep sweep)
    {
        ArgumentNullException.ThrowIfNull(sweep);
        var kind = Array.Find(ElementKindCatalogue.All, kind => kind.Name == sweep.Kind)!;
        using var window = new FakeWindow(Width, Height) { HasBridge = sweep.Bridge };
        var tree = Create(kind, [Array.Find(ElementKindCatalogue.All, static kind => kind.Name == nameof(Label))!]);
        using var ui = UiWindow.Attach(window, tree.Root, new("Edges", 0, 0));
        var calls = 0;
        foreach (var call in kind.EdgeCalls())
        {
            Refusals.Allow(() => call.Run(tree.Element));
            ui.Draw();
            calls++;
        }

        foreach (var input in Script(tree.Element))
        {
            _ = ElementInput.Handle(ui.Host, input);
            ui.Draw();
        }

        await Assert.That(calls).IsGreaterThan(0);
    }

    /// <summary>
    /// Verifies that every non-nullable text or list property of every element turns null into an empty value, as callers without
    /// nullable annotations, such as generated layouts, can pass null.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullForANonNullableProperty_ReadsBackEmpty()
    {
        var kept = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var kind in ElementKindCatalogue.All)
        {
            foreach (var check in kind.NullChecks)
            {
                if (check.KeepsNull())
                {
                    _ = kept.Add(check.Member);
                }
            }
        }

        await Assert.That(kept).IsEmpty();
    }

    /// <summary>Makes an element in a column, with children when it is a panel that takes them.</summary>
    /// <param name="kind">The element's kind.</param>
    /// <param name="children">The kinds of children to try adding.</param>
    /// <returns>The element and its root.</returns>
    private static FuzzTree Create(ElementKind kind, ElementKind[] children)
    {
        var element = kind.Make();
        var root = new Column();
        root.Add(element);
        if (element is IPanel panel)
        {
            foreach (var child in children)
            {
                Refusals.Allow(() => panel.Add(child.Make()));
            }
        }

        return new(root, element);
    }

    /// <summary>Makes a script of every kind of input aimed at an element: presses, drags, scrolls, every key and typing.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The events.</returns>
    private static IEnumerable<WindowEvent> Script(IElement element)
    {
        var x = (int)ElementDriver.MiddleX(element);
        var y = (int)ElementDriver.MiddleY(element);
        const uint left = (uint)PointerButtons.Left;
        yield return new(WindowEventKind.PointerMoved, x, y, 0, 0);
        yield return new(WindowEventKind.PointerDown, x, y, left, 0);
        yield return new(WindowEventKind.PointerMoved, x + Margin, y + Margin, left, 0);
        yield return new(WindowEventKind.PointerUp, x + Margin, y + Margin, left, 0);
        yield return new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Right, 0);
        yield return new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Right, 0);
        yield return new(WindowEventKind.Scrolled, x, y, unchecked((uint)-WindowEvent.ScrollNotch), 0);
        yield return new(WindowEventKind.Scrolled, x, y, (uint)WindowEvent.ScrollNotch, (uint)KeyModifiers.Shift);
        foreach (var key in Enum.GetValues<Key>())
        {
            yield return new(WindowEventKind.KeyDown, x, y, (uint)key, 0);
            yield return new(WindowEventKind.KeyDown, x, y, (uint)key, (uint)(KeyModifiers.Shift | KeyModifiers.Control));
            yield return new(WindowEventKind.KeyUp, x, y, (uint)key, 0);
        }

        yield return new(WindowEventKind.TextInput, x, y, 'a', 0);
        yield return new(WindowEventKind.PointerLeft, -1, -1, 0, 0);
    }

    /// <summary>Turns a generated code into a scroll amount of up to five notches either way, including parts of a notch.</summary>
    /// <param name="code">The generated code.</param>
    /// <returns>The scroll amount as the event carries it.</returns>
    private static uint Scroll(uint code) => unchecked((uint)((((int)(code % CodeLimit)) - (CodeLimit >> 1)) * WindowEvent.ScrollNotch / NotchParts));

    /// <summary>Runs one case and throws when anything but a documented refusal escapes.</summary>
    /// <param name="fuzz">The case.</param>
    private static void Run(ElementCase fuzz)
    {
        using var window = new FakeWindow(Width, Height) { HasBridge = fuzz.Bridge };
        var tree = Create(fuzz.Kind, fuzz.Children);
        Call(tree.Element, fuzz.Calls, false);
        using var ui = UiWindow.Attach(window, tree.Root, new("Fuzz", 0, 0));
        ui.Draw();
        Call(tree.Element, fuzz.Calls, true);
        for (var index = 0; index < fuzz.Events.Length; index++)
        {
            _ = ElementInput.Handle(ui.Host, fuzz.Events[index]);
            if (index % EventsPerFrame == 0)
            {
                ui.Draw();
            }
        }

        ui.Pump(0);
        ui.Draw();
        if (window.Tree is not { } published)
        {
            return;
        }

        Read(published, fuzz.Reader);
        ui.Draw();
    }

    /// <summary>Makes the calls made before or after the element joins the window.</summary>
    /// <param name="element">The element.</param>
    /// <param name="calls">The calls.</param>
    /// <param name="late">Whether to make the late ones.</param>
    private static void Call(IElement element, ElementCall[] calls, bool late)
    {
        foreach (var call in calls)
        {
            if (call.Late == late)
            {
                Refusals.Allow(() => call.Run(element));
            }
        }
    }

    /// <summary>Asks the published tree what a screen reader would, on nodes that exist and on ids that do not.</summary>
    /// <param name="tree">The published tree.</param>
    /// <param name="steps">The questions.</param>
    private static void Read(IAccessibleTree tree, ReaderStep[] steps)
    {
        var ids = new List<int>();
        Collect(tree, tree.RootId, ids);
        foreach (var step in steps)
        {
            // Most questions name a real node; the rest use any number, as a stale or confused reader might.
            var id = step.Pick % (ids.Count + 1) < ids.Count ? ids[step.Pick % (ids.Count + 1)] : step.Number;
            _ = step.Ask switch
            {
                ReaderAsk.Get => tree.Get(id) is not null,
                ReaderAsk.HitTest => tree.HitTest(step.Pick % Width, step.Number % Height) >= 0,
                ReaderAsk.DoAction => tree.DoAction(id, step.Number),
                ReaderAsk.Focus => tree.Focus(id),
                _ => tree.SetCaret(id, step.Number),
            };
        }
    }

    /// <summary>Collects every node id under a node.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The node to start from.</param>
    /// <param name="ids">The ids found so far.</param>
    private static void Collect(IAccessibleTree tree, int id, List<int> ids)
    {
        if (tree.Get(id) is not { } node)
        {
            return;
        }

        ids.Add(id);
        foreach (var child in node.Children)
        {
            Collect(tree, child, ids);
        }
    }

    /// <summary>An element under test and the column it sits in.</summary>
    /// <param name="Root">The column given to the window.</param>
    /// <param name="Element">The element.</param>
    private sealed record FuzzTree(Column Root, IElement Element);

    /// <summary>One fuzz case.</summary>
    /// <param name="Kind">The element's kind.</param>
    /// <param name="Calls">The calls to its public members.</param>
    /// <param name="Children">The kinds of children added when the element is a panel.</param>
    /// <param name="Events">The window input.</param>
    /// <param name="Reader">The screen reader's questions after the input.</param>
    /// <param name="Bridge">Whether the window publishes the tree to screen readers.</param>
    private sealed record ElementCase(ElementKind Kind, ElementCall[] Calls, ElementKind[] Children, WindowEvent[] Events, ReaderStep[] Reader, bool Bridge)
    {
        /// <inheritdoc/>
        public override string ToString() =>
            $"{Kind.Name} bridge {Bridge} calls [{string.Join("; ", Calls.Select(static call => call.ToString()))}] children [{string.Join(", ", Children.Select(static child => child.Name))}] "
            + $"events [{string.Join(", ", Events)}] reader [{string.Join(", ", Reader)}]";
    }

    /// <summary>One screen reader question.</summary>
    /// <param name="Ask">What is asked.</param>
    /// <param name="Pick">Picks a known node, or a point's x.</param>
    /// <param name="Number">An id, action, caret offset or point's y.</param>
    private sealed record ReaderStep(ReaderAsk Ask, int Pick, int Number);
}
