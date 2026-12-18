// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Fuzz tests of the lookups, events and writers of the AT-SPI types, one member at a time.</summary>
public sealed class AtSpiMembersFuzzTests
{
    /// <summary>The path of the handler that answers with the writers under test.</summary>
    private const string WriterPath = "/org/hyperpresentation/members";

    /// <summary>The interface the calls name.</summary>
    private const string WriterInterface = "org.hyperpresentation.Members";

    /// <summary>The longest generated text.</summary>
    private const int ShortText = 8;

    /// <summary>The bits of one half of a state mask.</summary>
    private const int HalfBits = 32;

    /// <summary>The longest wait for a signal or a reply.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>Gets text with no null character, which D-Bus strings cannot hold.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf("a", " ", "é", "😀", "-").Array[1, ShortText].Select(string.Concat);

    /// <summary>Gets each interface with its methods and properties.</summary>
    private static Table[] Tables { get; } =
    [
        new(AtSpiNames.AccessibleInterface, AtSpiAccessibleMethods.Methods, AtSpiAccessibleMethods.Properties),
        new(AtSpiNames.ActionInterface, AtSpiActionMethods.Methods, AtSpiActionMethods.Properties),
        new(AtSpiNames.ApplicationInterface, AtSpiApplicationMethods.Methods, AtSpiApplicationMethods.Properties),
        new(AtSpiNames.ComponentInterface, AtSpiComponentMethods.Methods, null),
        new(AtSpiNames.DocumentInterface, AtSpiDocumentMethods.Methods, null),
        new(AtSpiNames.TextInterface, AtSpiTextMethods.Methods, AtSpiTextMethods.Properties),
    ];

    /// <summary>Verifies each lookup finds exactly what its interface's table holds, and the description names every method.</summary>
    [Test]
    public void Lookups_FindWhatTheTablesHold()
    {
        var names = Tables.SelectMany(static table => table.Methods.Keys.Concat(table.Properties?.Keys ?? Enumerable.Empty<string>())).Append("Nothing").ToArray();

        Gen.Select(Gen.Int[0, Tables.Length - 1], Gen.Int[0, names.Length - 1], static (table, name) => new Pick(table, name))
            .Sample(
                pick =>
                {
                    var (interfaceName, methods, properties) = Tables[pick.Table];
                    var name = names[pick.Name];
                    var method = AtSpiInterfaces.TryGetMethod(interfaceName, name, out var found);
                    var property = AtSpiInterfaces.TryGetProperty(interfaceName, name, out var held);
                    var described = Encoding.UTF8.GetString(AtSpiIntrospection.Describe(interfaceName).Span);
                    return method == methods.ContainsKey(name)
                        && (!method || (found == methods[name] && described.Contains($"\"{name}\"", StringComparison.Ordinal)))
                        && property == (properties?.ContainsKey(name) == true)
                        && (!property || held == properties![name])
                        && AtSpiInterfaces.GetProperties(interfaceName).Count == (properties?.Count ?? 0);
                },
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies a state mask splits into two halves that make it again, and a member keeps what it was made with.</summary>
    [Test]
    public void StatesAndMembers_KeepWhatTheyAreGiven() =>
        Gen.Select(Gen.ULong, Texts, Texts, Texts, static (mask, name, input, output) => new Values(mask, name, input, output))
            .Sample(
                static values =>
                {
                    var halves = AtSpiStateMap.Split(values.Mask);
                    var member = new AtSpiMember(values.Name, values.Input, values.Output, values.Mask % (1 + 1) == 0);
                    return halves.Length == 1 + 1 && (halves[0] | ((ulong)halves[1] << HalfBits)) == values.Mask
                        && member.Name == values.Name && member.Input == values.Input && member.Output == values.Output
                        && member.IsProperty == (values.Mask % (1 + 1) == 0);
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies the interfaces of an element always include the accessible one, and the application one only at the root.</summary>
    [Test]
    public void Interfaces_FollowWhatTheElementHolds()
    {
        ScriptedAccessibleTree tree = new();

        Gen.Select(Gen.Int[ScriptedAccessibleTree.ApplicationId, ScriptedAccessibleTree.ButtonId], Gen.Int[0, ScriptedAccessibleTree.ButtonId], static (id, root) => new Pick(id, root))
            .Sample(
                pick =>
                {
                    var node = tree.Get(pick.Table)!;
                    var names = AtSpiAccessibleMethods.InterfacesOf(node, pick.Name);
                    return names.Contains(AtSpiNames.AccessibleInterface)
                        && names.Contains(AtSpiNames.ApplicationInterface) == (node.Id == pick.Name)
                        && names.Contains(AtSpiNames.ActionInterface) == (node.Actions.Length > 0)
                        && names.Contains(AtSpiNames.TextInterface) == (node.Text is not null);
                },
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies each event is sent from its element with the name and words it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_CarryWhatTheyWereGiven()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var emitter = harness.Emitter;
        var session = harness.Session;

        var events = Gen.Select(
            Gen.Int[ScriptedAccessibleTree.WindowId, ScriptedAccessibleTree.ButtonId],
            Gen.Int[0, ShortText],
            Gen.Bool,
            Texts,
            static (id, number, flag, text) => new Event(id, number, flag, text));

        await events
            .SampleAsync(
                async next =>
                {
                    var path = AtSpiPaths.For(next.Id, session.RootId);
                    emitter.StateChanged(next.Id, next.Text, next.Flag);
                    var state = await Next(harness, AtSpiNames.StateChangedSignal);
                    emitter.PropertyChanged(next.Id, next.Text, next.Text);
                    var property = await Next(harness, AtSpiNames.PropertyChangeSignal);
                    emitter.Announce(next.Id, next.Text);
                    var announced = await Next(harness, AtSpiNames.AnnouncementSignal);
                    emitter.ChildrenChanged(next.Id, next.Flag, next.Number, ScriptedAccessibleTree.ButtonId);
                    var child = await Next(harness, AtSpiNames.ChildrenChangedSignal);
                    emitter.CaretMoved(next.Id, next.Number);
                    var caret = await Next(harness, AtSpiNames.TextCaretMovedSignal);
                    emitter.TextChanged(next.Id, next.Flag, next.Number, next.Text);
                    var changed = await Next(harness, AtSpiNames.TextChangedSignal);
                    emitter.WindowActivity(next.Id, next.Flag);
                    var activity = await Next(harness, next.Flag ? AtSpiNames.ActivateSignal : AtSpiNames.DeactivateSignal);
                    emitter.FocusMoved(next.Id);
                    var focused = await Next(harness, AtSpiNames.StateChangedSignal);
                    var focus = await Next(harness, AtSpiNames.FocusSignal);

                    return session.BusName == harness.ServerName && session.Logger == NullLogger.Instance
                        && state.Path == path && state.Detail == next.Text && state.First == (next.Flag ? 1 : 0)
                        && property.Detail == next.Text && announced.Path == path
                        && child.First == next.Number && caret.First == next.Number
                        && changed.First == next.Number && changed.Second == next.Text.EnumerateRunes().Count() && changed.Detail == (next.Flag ? "insert" : "delete")
                        && activity.Path == path && focused.Detail == "focused" && focus.Path == path;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies a call holds what it was made with, and the map and variant writers write what a reader reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CallsAndWriters_HoldWhatTheyWereGiven()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var session = harness.Session;
        var node = session.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var given = new Values(0, string.Empty, string.Empty, string.Empty);
        var held = false;
        harness.Connection.AddMethodHandler(
            WriterPath,
            false,
            request =>
            {
                var call = new AtSpiCall(session, node, request);
                held = call.Session == session && call.Node == node && call.Request == request;
                var isMap = request.Message.Member == nameof(AtSpiWire.WriteStringMap);
                var writer = request.CreateReplyWriter(isMap ? "a{ss}" : "v");
                try
                {
                    if (isMap)
                    {
                        AtSpiWire.WriteStringMap(ref writer, new Dictionary<string, string>(StringComparer.Ordinal) { [given.Name] = given.Input });
                    }
                    else
                    {
                        AtSpiWire.WriteReferenceVariant(ref writer, session, ScriptedAccessibleTree.ButtonId);
                    }

                    request.Reply(writer.CreateMessage());
                }
                finally
                {
                    writer.Dispose();
                }
            });

        await Gen.Select(Texts, Texts, static (name, input) => new Values(0, name, input, string.Empty))
            .SampleAsync(
                async next =>
                {
                    given = next;
                    var map = await harness.CallAsync(WriterPath, WriterInterface, nameof(AtSpiWire.WriteStringMap), AtSpiReplies.ReadMap).WaitAsync(Wait);
                    var signature = await harness.CallAsync(WriterPath, WriterInterface, nameof(AtSpiWire.WriteReferenceVariant), ReadSignature).WaitAsync(Wait);
                    return held && map.Count == 1 && map[next.Name] == next.Input && signature == "(so)";
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Reads the signature a variant opens with.</summary>
    /// <param name="message">The reply.</param>
    /// <returns>The signature.</returns>
    private static string ReadSignature(DBusMessage message) => message.GetBodyReader().ReadSignature();

    /// <summary>Waits for the next signal of a member.</summary>
    /// <param name="harness">The bus.</param>
    /// <param name="member">The member.</param>
    /// <returns>The signal.</returns>
    private static Task<AtSpiSignal> Next(AtSpiHandlerHarness harness, string member) => harness.NextSignalAsync(member).WaitAsync(Wait);

    /// <summary>An interface and its tables.</summary>
    /// <param name="Interface">The interface.</param>
    /// <param name="Methods">The methods.</param>
    /// <param name="Properties">The properties, when it has any.</param>
    private sealed record Table(string Interface, Dictionary<string, AtSpiMethod> Methods, Dictionary<string, AtSpiProperty>? Properties);

    /// <summary>Two generated places.</summary>
    /// <param name="Table">The first.</param>
    /// <param name="Name">The second.</param>
    private sealed record Pick(int Table, int Name);

    /// <summary>Generated values.</summary>
    /// <param name="Mask">A state mask.</param>
    /// <param name="Name">A name.</param>
    /// <param name="Input">The input signature.</param>
    /// <param name="Output">The output signature.</param>
    private sealed record Values(ulong Mask, string Name, string Input, string Output);

    /// <summary>One event.</summary>
    /// <param name="Id">The element.</param>
    /// <param name="Number">An index or offset.</param>
    /// <param name="Flag">Whether it is on.</param>
    /// <param name="Text">Its words.</param>
    private sealed record Event(int Id, int Number, bool Flag, string Text);
}
