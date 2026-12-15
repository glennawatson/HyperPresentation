// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Serves random trees to a screen reader stand-in that calls any method and reads any property of any element, known or not, with
/// any arguments, while the tree changes under it. Every call must be answered, and the server must go on answering.
/// </summary>
public sealed class AtSpiFuzzTests
{
    /// <summary>One past the last text granularity.</summary>
    private const int Granularities = 6;

    /// <summary>The most elements in a tree.</summary>
    private const int MostNodes = 7;

    /// <summary>The first number no element of the tree has.</summary>
    private const int FirstStranger = 1000;

    /// <summary>The most calls and changes in one case.</summary>
    private const int MostSteps = 30;

    /// <summary>The number of arguments every method call carries.</summary>
    private const int Arguments = 4;

    /// <summary>The range of the numbers picks are made from.</summary>
    private const int Choices = 10_000;

    /// <summary>The largest coordinate or offset an argument often has.</summary>
    private const int Near = 120;

    /// <summary>The longest an answer may take.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>The interfaces a caller may name.</summary>
    private static readonly string[] Interfaces =
    [
        AtSpiNames.AccessibleInterface, AtSpiNames.ComponentInterface, AtSpiNames.ActionInterface, AtSpiNames.TextInterface, AtSpiNames.DocumentInterface,
        AtSpiNames.ApplicationInterface, "org.freedesktop.DBus.Introspectable", "org.example.Unknown",
    ];

    /// <summary>The kinds of step.</summary>
    private enum Ask
    {
        /// <summary>Calls a method.</summary>
        Method = 0,

        /// <summary>Reads one property.</summary>
        Get = 1,

        /// <summary>Reads every property of an interface.</summary>
        GetAll = 2,

        /// <summary>Calls a method the properties interface does not have.</summary>
        Set = 3,

        /// <summary>Changes the tree.</summary>
        Change = 4,
    }

    /// <summary>Gets text with sentences, lines and pairs.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf("a", "Word", " ", ". ", "? ", "\n", "é", "😀", "-").Array[0, 12].Select(string.Concat);

    /// <summary>Gets a role, often one that readers treat specially.</summary>
    private static Gen<AccessibleRole> Roles { get; } = Gen.Frequency(
        (FuzzCounts.Rare, Gen.OneOf(AccessibleRole.Window, AccessibleRole.Dialog, AccessibleRole.Edit)),
        (FuzzCounts.Rare, Gen.Int[0, Enum.GetValues<AccessibleRole>().Length].Select(static value => (AccessibleRole)value)));

    /// <summary>Gets a place in a text, often near its start.</summary>
    private static Gen<int> Places { get; } = Gen.Frequency((FuzzCounts.Rare, Gen.Int[-1, Near]), (FuzzCounts.Rare, Gen.Int[0, Granularities]));

    /// <summary>Gets an element without its place in the tree.</summary>
    private static Gen<Element> Elements { get; } = Gen.Select(
        Gen.Select(Roles, Gen.UInt, Texts, Texts),
        Gen.Select(Gen.Int[-Near, Near], Gen.Int[-Near, Near], Gen.Int[0, Near], Gen.Int[0, Near], static (x, y, width, height) => new AccessibleBounds(x, y, width, height)),
        Gen.Select(Gen.Int[0, MostNodes], Gen.Int[0, MostNodes], Gen.Int[0, MostNodes], Gen.OneOf(string.Empty, "main", "navigation", "form", "other")),
        Texts.Array[0, 3],
        Gen.Select(Texts, Places, Places, Places, static (value, caret, start, end) => new AccessibleText(value, caret, start, end)).Null(),
        static (role, bounds, places, actions, text) => new Element(
            new(0, 0, role.Item1, role.Item3, role.Item4, (AccessibleStates)role.Item2, bounds, [], places.Item1, places.Item2, places.Item3, places.Item4, actions, text, 0)));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Ask.Method, Ask.Get)), (FuzzCounts.Rare, Gen.Enum<Ask>())),
        Gen.Int[0, Choices],
        Gen.Frequency((FuzzCounts.Rare, Gen.Const(Array.IndexOf(Interfaces, AtSpiNames.TextInterface))), (FuzzCounts.Rare + FuzzCounts.Rare, Gen.Int[0, Interfaces.Length - 1])),
        Gen.Int[0, Choices],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[-1, Near]), (FuzzCounts.Common, Gen.Int[0, Granularities]), (FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Rare, Gen.Int)).Array[Arguments],
        Gen.Int[0, Enum.GetValues<AccessibleChangeKind>().Length].Select(static value => (AccessibleChangeKind)value),
        Elements,
        Gen.Int[0, Choices],
        static (ask, path, interfaceAt, member, values, change, next, keep) => new Step(ask, path, interfaceAt, member, values, change, next.Node, keep));

    /// <summary>Verifies the window of any element is found however the parents are arranged, loops included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParentChain_FindsItsWindow()
    {
        var checkedCases = 0;
        Gen.Select(Roles, Gen.Int[0, MostNodes]).Array[1, MostNodes].Sample(
            chain =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = new ScriptedAccessibleTree();
                tree.Clear();
                for (var i = 0; i < chain.Length; i++)
                {
                    tree.Put(new(i, chain[i].Item2 - 1, chain[i].Item1, string.Empty, string.Empty, default, default, [], 0, 0, 0, string.Empty, [], null, 0));
                }

                return AtSpiGeometry.WindowOf(tree, tree.Get(0)!)?.Id == FirstWindow(chain);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies every call on a random tree is answered, as the tree changes under the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCallOnAnyTree_IsAnswered()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);
        var checkedCases = 0;
        await Gen.Select(Elements.Array[1, MostNodes], Gen.Int[0, Choices].Array[MostNodes], Steps.Array[1, MostSteps]).SampleAsync(
            async (elements, parents, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                tree.Fault = null;
                Fill(tree, elements, parents);
                var held = Array.TrueForAll(elements, static element => ReadsAsWritten(element.Node));
                foreach (var step in steps)
                {
                    tree.Fault = step.Ask != Ask.Change && step.Keep % (MostSteps + MostSteps) == 0 ? new InvalidOperationException("The tree is changing.") : null;
                    if (step.Ask == Ask.Change)
                    {
                        Change(harness, tree, step, elements.Length);
                        continue;
                    }

                    await Answered(harness, tree, step, elements.Length);
                }

                return held;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies every method and property of every element of a random tree is answered, one that is not there included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTree_AnswersEveryMemberOfEveryElement()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);
        var checkedCases = 0;
        await Gen.Select(Elements.Array[1, MostNodes], Gen.Int[0, Choices].Array[MostNodes], Steps).SampleAsync(
            async (elements, parents, step) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                tree.Fault = null;
                Fill(tree, elements, parents);
                OfferEverything(tree, elements.Length);
                for (var element = 0; element <= elements.Length; element++)
                {
                    var path = AtSpiPaths.For(ScriptedAccessibleTree.ApplicationId + element, tree.RootId);
                    await AskEverything(harness, path, step);

                    // A child, a line and a place before the first and at the first, whatever the step's numbers are.
                    await AskEverything(harness, path, step with { Values = [-1, -1, -1, -1] });
                    await AskEverything(harness, path, step with { Values = [0, 0, 0, 0] });
                }

                return true;
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies an element its parent does not list has no place among the parent's children.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDisownedElement_HasNoPlaceInItsParent()
    {
        var checkedCases = 0;
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var parent = harness.Tree.Get(button.ParentId)!;
        var path = AtSpiPaths.For(button.Id, harness.Tree.RootId);
        await Gen.Bool.SampleAsync(
            async listed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                harness.Tree.Put(listed ? parent : parent with { Children = [ScriptedAccessibleTree.EditId] });
                var index = await harness.CallAsync(path, AtSpiNames.AccessibleInterface, "GetIndexInParent", AtSpiReplies.ReadInt);
                return listed == (index >= 0);
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies a window that becomes active or stops being active is announced as such.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowActivity_IsAnnounced()
    {
        var checkedCases = 0;
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var window = harness.Tree.Get(ScriptedAccessibleTree.WindowId)!;
        var off = window with { States = window.States & ~AccessibleStates.Active };
        var on = window with { States = window.States | AccessibleStates.Active };
        await Gen.Bool.SampleAsync(
            async active =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                harness.Apply(new(AccessibleChangeKind.States, window.Id, active ? off : on, active ? on : off));
                var signal = await harness.NextSignalAsync(active ? AtSpiNames.ActivateSignal : AtSpiNames.DeactivateSignal);
                return signal.Path == ScriptedAccessibleTree.WindowPath;
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies a child added or removed under any parent, one not in the tree included, is announced to that parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChildOfAnyParent_IsAnnounced()
    {
        var checkedCases = 0;
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var parents = Gen.OneOf(Gen.Const(button.ParentId), Gen.Int[FirstStranger, FirstStranger + FirstStranger]);
        await Gen.Select(parents, Gen.Bool).SampleAsync(
            async (parent, added) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var child = button with { ParentId = parent };
                var kind = added ? AccessibleChangeKind.Added : AccessibleChangeKind.Removed;
                harness.Apply(new(kind, child.Id, added ? null : child, added ? child : null));
                var signal = await harness.NextSignalAsync(AtSpiNames.ChildrenChangedSignal);
                return signal.Detail == (added ? "add" : "remove");
            },
            iter: FuzzCounts.Common + FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Makes every element below the application a document with actions and text, so that each offers every interface.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="count">The number of elements.</param>
    private static void OfferEverything(ScriptedAccessibleTree tree, int count)
    {
        for (var element = 1; element < count; element++)
        {
            var node = tree.Get(ScriptedAccessibleTree.ApplicationId + element)!;
            tree.Put(node with { Role = AccessibleRole.Document, Actions = [.. node.Actions, "open"], Text = node.Text ?? new AccessibleText("word", 0, 0, 0) });
        }
    }

    /// <summary>Calls every method and reads every property an element's path offers.</summary>
    /// <param name="harness">The server and the caller.</param>
    /// <param name="path">The path.</param>
    /// <param name="step">The arguments.</param>
    /// <returns>A task.</returns>
    private static async Task AskEverything(AtSpiHandlerHarness harness, string path, Step step)
    {
        for (var at = 0; at < Interfaces.Length; at++)
        {
            var methods = AtSpiInterfaces.GetMethodNames(Interfaces[at]).Count();
            for (var member = 0; member < methods; member++)
            {
                await Send(harness, path, step with { Ask = Ask.Method, Interface = at, Member = member, Keep = 1 });
            }

            var properties = AtSpiInterfaces.GetPropertyNames(Interfaces[at]).Count();
            for (var member = 0; member < properties; member++)
            {
                await Send(harness, path, step with { Ask = Ask.Get, Interface = at, Member = member, Keep = 1 });
            }
        }
    }

    /// <summary>Puts the elements in the tree as one application, each under an earlier one.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="elements">The elements.</param>
    /// <param name="parents">Chooses each element's parent.</param>
    private static void Fill(ScriptedAccessibleTree tree, Element[] elements, int[] parents)
    {
        tree.Clear();
        var above = new int[elements.Length];
        for (var index = 1; index < elements.Length; index++)
        {
            above[index] = ScriptedAccessibleTree.ApplicationId + (parents[index] % index);
        }

        for (var index = 0; index < elements.Length; index++)
        {
            var id = ScriptedAccessibleTree.ApplicationId + index;
            var children = Enumerable.Range(1, Math.Max(0, elements.Length - 1)).Where(child => above[child] == id).Select(static child => ScriptedAccessibleTree.ApplicationId + child).ToArray();

            // Now and then a parent lists a child that is not there, as a tree changing under a reader does.
            if (parents[index] < Choices / MostNodes)
            {
                children = [.. children, parents[index]];
            }

            tree.Put(elements[index].Node with
            {
                Id = id,
                ParentId = Parent(index, above[index], parents[index]),
                Role = index == 0 ? AccessibleRole.Application : elements[index].Node.Role,
                Children = children,
            });
        }
    }

    /// <summary>Chooses an element's parent, now and then one that is not there, as a tree changing under a reader can.</summary>
    /// <param name="index">The element's place.</param>
    /// <param name="above">The parent its place gives it.</param>
    /// <param name="choice">Chooses the fault.</param>
    /// <returns>The parent's id.</returns>
    private static int Parent(int index, int above, int choice) => (index, choice % (MostNodes + MostNodes)) switch
    {
        (0, _) => -1,
        (_, 0) => Choices,
        (_, 1) => ScriptedAccessibleTree.ApplicationId,
        _ => above,
    };

    /// <summary>Follows parents from the first element, one step at most for each element, to the first window or dialog.</summary>
    /// <param name="chain">Each element's role and one more than its parent.</param>
    /// <returns>The window's id, or <see langword="null"/> when there is none.</returns>
    private static int? FirstWindow((AccessibleRole Role, int Above)[] chain)
    {
        var at = 0;
        for (var step = 0; step < chain.Length && at >= 0 && at < chain.Length; step++)
        {
            if (chain[at].Role is AccessibleRole.Window or AccessibleRole.Dialog)
            {
                return at;
            }

            at = chain[at].Above - 1;
        }

        return null;
    }

    /// <summary>Checks the text helpers read an element as it was written.</summary>
    /// <param name="node">The element.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool ReadsAsWritten(AccessibleNode node) =>
        AtSpiTextMethods.ValueOf(node) == (node.Text?.Value ?? string.Empty)
        && AtSpiTextMethods.HasSelection(node) == (node.Text is { } text && text.SelectionStart >= 0 && text.SelectionEnd > text.SelectionStart);

    /// <summary>Changes an element and has the server announce it.</summary>
    /// <param name="harness">The server.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="step">The step.</param>
    /// <param name="count">The number of elements.</param>
    private static void Change(AtSpiHandlerHarness harness, ScriptedAccessibleTree tree, Step step, int count)
    {
        var id = ScriptedAccessibleTree.ApplicationId + (step.Path % (count + 1));
        var before = tree.Get(id);
        var after = before is null ? null : Changed(before, step, count);
        if (after is not null)
        {
            tree.Put(after);
        }

        harness.Apply(new(step.Change, id, before, step.Member % MostNodes == 0 ? null : after) { Message = step.Path % MostNodes == 0 ? null : step.Next.Name });
    }

    /// <summary>Makes an element as it might next be: new words and states, some children gone or added, and its text edited.</summary>
    /// <param name="before">The element now.</param>
    /// <param name="step">The step, which carries the new values.</param>
    /// <param name="count">The number of elements.</param>
    /// <returns>The element.</returns>
    private static AccessibleNode Changed(AccessibleNode before, Step step, int count)
    {
        var next = step.Next;
        int[] added = step.Keep % MostNodes == 0 ? [ScriptedAccessibleTree.ApplicationId + (step.Member % count)] : [];
        int[] children = [.. before.Children.Where((_, index) => (step.Keep & (1 << index)) != 0), .. added];
        var text = before.Text;
        if (next.Text is { } written)
        {
            // Text mostly changes in the middle, keeping what is before and after.
            var old = text?.Value ?? string.Empty;
            var from = step.Keep % (old.Length + 1);
            var to = from + (step.Member % (old.Length - from + 1));
            text = written with { Value = string.Concat(old.AsSpan(0, from), written.Value, old.AsSpan(to)) };
        }

        return before with
        {
            Name = (step.Keep & 1) == 0 ? before.Name : next.Name,
            Description = (step.Keep & 1) == 0 ? before.Description : next.Description,
            States = before.States ^ next.States,
            Bounds = next.Bounds,
            Children = children,
            Text = (step.Keep % MostNodes) == 1 ? null : text,
        };
    }

    /// <summary>Makes one call and waits for its answer, an error being an answer.</summary>
    /// <param name="harness">The server and the caller.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="step">The step.</param>
    /// <param name="count">The number of elements.</param>
    /// <returns>A task.</returns>
    private static async Task Answered(AtSpiHandlerHarness harness, ScriptedAccessibleTree tree, Step step, int count)
    {
        var id = ScriptedAccessibleTree.ApplicationId + (step.Path % (count + 1));
        var path = (step.Path % MostSteps) switch
        {
            0 => AtSpiNames.RootPath,
            1 => AtSpiNames.NullPath,
            1 + 1 => AtSpiNames.ObjectPrefix,
            1 + 1 + 1 => $"{AtSpiNames.ObjectPrefix}/unknown",
            _ => AtSpiPaths.For(id, tree.RootId),
        };
        await Send(harness, path, step);
    }

    /// <summary>Makes a step's call on a path and waits for its answer, an error being an answer.</summary>
    /// <param name="harness">The server and the caller.</param>
    /// <param name="path">The element's path.</param>
    /// <param name="step">The step.</param>
    /// <returns>A task.</returns>
    private static async Task Send(AtSpiHandlerHarness harness, string path, Step step)
    {
        using var timeout = new CancellationTokenSource(Wait);
        try
        {
            using var reply = await harness.Client.CallAsync(Call(harness.ServerName, path, step), timeout.Token);
        }
        catch (DBusErrorException)
        {
            // Unknown elements, methods and arguments are refused with an error.
        }
    }

    /// <summary>Writes the call a step makes.</summary>
    /// <param name="server">The server's name.</param>
    /// <param name="path">The element's path.</param>
    /// <param name="step">The step.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Call(string server, string path, Step step)
    {
        var interfaceName = Interfaces[step.Interface];
        var properties = step.Ask != Ask.Method;
        var names = (properties ? AtSpiInterfaces.GetPropertyNames(interfaceName) : AtSpiInterfaces.GetMethodNames(interfaceName)).ToArray();
        var name = names.Length == 0 || step.Keep % MostNodes == 0 ? "Introspect" : names[step.Member % names.Length];
        var member = step.Ask switch
        {
            Ask.Method => name,
            Ask.Get => "Get",
            Ask.GetAll => "GetAll",
            _ => "Set",
        };
        var writer = DBusMessageWriter.MethodCall(server, path, properties ? AtSpiNames.PropertiesInterface : interfaceName, member, properties ? "ss" : "iiii");
        try
        {
            if (properties)
            {
                writer.WriteString(interfaceName);
                writer.WriteString(name);
            }
            else
            {
                foreach (var value in step.Values)
                {
                    writer.WriteInt32(value);
                }
            }

            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>One element without its place in the tree.</summary>
    /// <param name="Node">The element.</param>
    private sealed record Element(AccessibleNode Node);

    /// <summary>One step.</summary>
    /// <param name="Ask">What is done.</param>
    /// <param name="Path">Chooses the element.</param>
    /// <param name="Interface">Chooses the interface.</param>
    /// <param name="Member">Chooses the member.</param>
    /// <param name="Values">The arguments.</param>
    /// <param name="Change">The change made.</param>
    /// <param name="Next">The values a changed element takes.</param>
    /// <param name="Keep">Chooses what of the element stays.</param>
    private sealed record Step(Ask Ask, int Path, int Interface, int Member, int[] Values, AccessibleChangeKind Change, AccessibleNode Next, int Keep);
}
