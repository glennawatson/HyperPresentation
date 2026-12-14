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
    /// <summary>The most elements in a tree.</summary>
    private const int MostNodes = 7;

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

    /// <summary>Gets an element without its place in the tree.</summary>
    private static Gen<Element> Elements { get; } = Gen.Select(
        Gen.Select(Gen.Int[0, Enum.GetValues<AccessibleRole>().Length], Gen.UInt, Texts, Texts),
        Gen.Select(Gen.Int[-Near, Near], Gen.Int[-Near, Near], Gen.Int[0, Near], Gen.Int[0, Near], static (x, y, width, height) => new AccessibleBounds(x, y, width, height)),
        Gen.Select(Gen.Int[0, MostNodes], Gen.Int[0, MostNodes], Gen.Int[0, MostNodes], Gen.OneOf(string.Empty, "main", "navigation", "form", "other")),
        Texts.Array[0, 3],
        Gen.Select(Texts, Gen.Int[-1, Near], Gen.Int[-1, Near], Gen.Int[-1, Near], static (value, caret, start, end) => new AccessibleText(value, caret, start, end)).Null(),
        static (role, bounds, places, actions, text) => new Element(
            new(0, 0, (AccessibleRole)role.Item1, role.Item3, role.Item4, (AccessibleStates)role.Item2, bounds, [], places.Item1, places.Item2, places.Item3, places.Item4, actions, text, 0)));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.OneOf(Ask.Method, Ask.Get)), (FuzzCounts.Rare, Gen.Enum<Ask>())),
        Gen.Int[0, Choices],
        Gen.Int[0, Interfaces.Length - 1],
        Gen.Int[0, Choices],
        Gen.Frequency((FuzzCounts.Common, Gen.Int[-1, Near]), (FuzzCounts.Rare, Gen.Int)).Array[Arguments],
        Gen.Enum<AccessibleChangeKind>(),
        Elements,
        Gen.Int[0, Choices],
        static (ask, path, interfaceAt, member, values, change, next, keep) => new Step(ask, path, interfaceAt, member, values, change, next.Node, keep));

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
                Fill(tree, elements, parents);
                foreach (var step in steps)
                {
                    if (step.Ask == Ask.Change)
                    {
                        Change(harness, tree, step, elements.Length);
                        continue;
                    }

                    await Answered(harness, tree, step, elements.Length);
                }

                return true;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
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
                ParentId = index == 0 ? -1 : above[index],
                Role = index == 0 ? AccessibleRole.Application : elements[index].Node.Role,
                Children = children,
            });
        }
    }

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
            _ => AtSpiPaths.For(id, tree.RootId),
        };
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
