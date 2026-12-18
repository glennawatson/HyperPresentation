// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Puts one element in a column in a window drawn on the CPU backend and sends it random pointer, key, scroll and typing events and
/// screen reader questions, checking a rule about the element after every event.
/// </summary>
internal static class ElementInWindow
{
    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 240;

    /// <summary>The random cases run for one element.</summary>
    private const int Iterations = 40;

    /// <summary>The most window events in one case.</summary>
    private const int MostEvents = 30;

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

    /// <summary>Gets random input, screen reader questions, and whether the window publishes to screen readers.</summary>
    private static Gen<InputCase> Cases { get; } = Gen.Select(
        Events.Array[0, MostEvents],
        ReaderSteps.Array[0, MostEvents],
        Gen.Bool,
        static (events, reader, bridge) => new InputCase(events, reader, bridge));

    /// <summary>
    /// Sends a new element random input and a screen reader's random questions. An exception, other than a documented refusal of
    /// an argument, fails the check, and so does the rule being false after any event.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="make">Makes the element, set up as the case needs.</param>
    /// <param name="rule">The rule that must hold for the element after every event.</param>
    /// <returns><see langword="true"/> once every case has kept the rule.</returns>
    /// <exception cref="InvalidOperationException">A case broke the rule or threw; the message has the seed, the case and the failure.</exception>
    internal static bool KeepsRule<T>(Func<T> make, Func<T, bool> rule)
        where T : IElement
    {
        ArgumentNullException.ThrowIfNull(make);
        ArgumentNullException.ThrowIfNull(rule);
        var lastFailure = "the rule was false";
        try
        {
            Cases.Sample(
                fuzz =>
                {
                    try
                    {
                        return Run(make(), rule, fuzz);
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        lastFailure = exception.ToString();
                        return false;
                    }
                },
                iter: Iterations,
                threads: 1);
        }
        catch (CsCheckException exception)
        {
            throw new InvalidOperationException($"{exception.Message} The last failure: {lastFailure}", exception);
        }

        return true;
    }

    /// <summary>Puts an element in a column, with a label inside it when it is a panel that takes one.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The column.</returns>
    private static Column Hold(IElement element)
    {
        var root = new Column();
        root.Add(element);
        if (element is IPanel panel)
        {
            Refusals.Allow(() => panel.Add(new Label { Text = "Inside" }));
        }

        return root;
    }

    /// <summary>Runs one random case.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="rule">The rule that must hold after every event.</param>
    /// <param name="fuzz">The case.</param>
    /// <returns>Whether the rule held throughout.</returns>
    private static bool Run<T>(T element, Func<T, bool> rule, InputCase fuzz)
        where T : IElement
    {
        using var window = new FakeWindow(Width, Height) { HasBridge = fuzz.Bridge };
        using var root = Hold(element);
        using var ui = UiWindow.Attach(window, root, new("Fuzz", 0, 0));
        ui.Draw();
        if (!rule(element))
        {
            return false;
        }

        for (var index = 0; index < fuzz.Events.Length; index++)
        {
            _ = ElementInput.Handle(ui.Host, fuzz.Events[index]);
            if (!rule(element))
            {
                return false;
            }

            if (index % EventsPerFrame == 0)
            {
                ui.Draw();
            }
        }

        ui.Pump(0);
        ui.Draw();
        if (window.Tree is { } published)
        {
            Read(published, fuzz.Reader);
            ui.Draw();
        }

        return rule(element);
    }

    /// <summary>Turns a generated code into a scroll amount of up to five notches either way, including parts of a notch.</summary>
    /// <param name="code">The generated code.</param>
    /// <returns>The scroll amount as the event carries it.</returns>
    private static uint Scroll(uint code) => unchecked((uint)((((int)(code % CodeLimit)) - (CodeLimit >> 1)) * WindowEvent.ScrollNotch / NotchParts));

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

    /// <summary>One random case.</summary>
    /// <param name="Events">The window input.</param>
    /// <param name="Reader">The screen reader's questions after the input.</param>
    /// <param name="Bridge">Whether the window publishes the tree to screen readers.</param>
    private sealed record InputCase(WindowEvent[] Events, ReaderStep[] Reader, bool Bridge)
    {
        /// <inheritdoc/>
        public override string ToString() => $"bridge {Bridge} events [{string.Join(", ", Events)}] reader [{string.Join(", ", Reader)}]";
    }

    /// <summary>One screen reader question.</summary>
    /// <param name="Ask">What is asked.</param>
    /// <param name="Pick">Picks a known node, or a point's x.</param>
    /// <param name="Number">An id, action, caret offset or point's y.</param>
    private sealed record ReaderStep(ReaderAsk Ask, int Pick, int Number);
}
