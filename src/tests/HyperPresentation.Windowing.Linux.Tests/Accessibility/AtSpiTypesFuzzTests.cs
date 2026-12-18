// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Fuzz tests that call each AT-SPI type with generated input, over a private bus.</summary>
public sealed class AtSpiTypesFuzzTests
{
    /// <summary>The path of the handler that answers with the writers under test.</summary>
    private const string WriterPath = "/org/hyperpresentation/fuzz";

    /// <summary>The interface the calls name.</summary>
    private const string WriterInterface = "org.hyperpresentation.Fuzz";

    /// <summary>The signature of the arguments every generated call is given.</summary>
    private const string FourNumbers = "iiii";

    /// <summary>The numbers in <see cref="FourNumbers"/>.</summary>
    private const int Numbers = 4;

    /// <summary>The longest generated text.</summary>
    private const int ShortText = 8;

    /// <summary>The longest a call may take.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>Gets text with no null character, which D-Bus strings cannot hold.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf("a", " ", "é", "😀", "\n", "-").Array[0, ShortText].Select(string.Concat);

    /// <summary>Verifies every member and property of every interface answers, whatever numbers it is called with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMemberAndProperty_IsAnswered()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        Asked[] all =
        [
            .. Methods(AtSpiNames.AccessibleInterface, AtSpiAccessibleMethods.Methods),
            .. Methods(AtSpiNames.ActionInterface, AtSpiActionMethods.Methods),
            .. Methods(AtSpiNames.ApplicationInterface, AtSpiApplicationMethods.Methods),
            .. Methods(AtSpiNames.ComponentInterface, AtSpiComponentMethods.Methods),
            .. Methods(AtSpiNames.DocumentInterface, AtSpiDocumentMethods.Methods),
            .. Properties(AtSpiNames.AccessibleInterface, AtSpiAccessibleMethods.Properties),
            .. Properties(AtSpiNames.ActionInterface, AtSpiActionMethods.Properties),
            .. Properties(AtSpiNames.ApplicationInterface, AtSpiApplicationMethods.Properties),
        ];
        var cases = Gen.Select(
            Gen.Int[0, all.Length - 1],
            Gen.Int[ScriptedAccessibleTree.ApplicationId, ScriptedAccessibleTree.ButtonId],
            Gen.Int[-Numbers, Numbers].Array[Numbers],
            static (member, node, values) => new Call(member, node, values));

        await cases.SampleAsync(
            async call =>
            {
                var asked = all[call.Member];
                var path = AtSpiPaths.For(call.Node, ScriptedAccessibleTree.ApplicationId);
                await Answered(harness, path, asked, call.Values);
                return true;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);
    }

    /// <summary>Verifies what the call and wire types write is read back as it was given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Replies_HoldWhatTheyWereGiven()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var given = new Given(string.Empty, 0);
        harness.Connection.AddMethodHandler(WriterPath, false, request => Write(harness.Session, request, given));

        await Gen.Select(Texts, Gen.Int[-1, int.MaxValue], static (text, number) => new Given(text, number))
            .SampleAsync(
                async next =>
                {
                    given = next;
                    var text = await Ask(harness, nameof(AtSpiCall.ReplyString), AtSpiReplies.ReadString);
                    var number = await Ask(harness, nameof(AtSpiCall.ReplyInt32), AtSpiReplies.ReadInt);
                    var unsigned = await Ask(harness, nameof(AtSpiCall.ReplyUInt32), AtSpiReplies.ReadUInt);
                    var truth = await Ask(harness, nameof(AtSpiCall.ReplyBool), AtSpiReplies.ReadBool);
                    var reference = await Ask(harness, nameof(AtSpiCall.ReplyReference), AtSpiReplies.ReadReferencePath);
                    var map = await Ask(harness, nameof(AtSpiCall.ReplyStringMap), AtSpiReplies.ReadMap);
                    var wire = await Ask(harness, nameof(AtSpiWire.WriteReference), AtSpiReplies.ReadReferencePath);
                    var box = await Ask(harness, nameof(AtSpiWire.WriteRectangle), AtSpiReplies.ReadBox);
                    var path = next.Number < 0 ? AtSpiNames.NullPath : AtSpiPaths.For(next.Number, ScriptedAccessibleTree.ApplicationId);
                    return text == next.Text && number == next.Number && unsigned == (uint)next.Number && truth == (next.Number > 0)
                        && reference == path && wire == path && map.Count == 1 && map[next.Text] == next.Text
                        && box == new AtSpiReplies.Box(next.Number, next.Number, next.Number, next.Number);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies a call to a path that is no element is refused by the dispatcher and by the handler over it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task APathThatIsNoElement_IsRefused()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var handler = new AtSpiObjectHandler(harness.Session);
        harness.Connection.AddMethodHandler(
            WriterPath,
            false,
            request =>
            {
                if (request.Message.Interface == WriterInterface)
                {
                    handler.Handle(request);
                    return;
                }

                AtSpiDispatcher.Handle(harness.Session, request);
            });

        await Gen.Select(Gen.Char['a', 'z'].Array[1, ShortText], Gen.Bool, static (name, handled) => new Stray(new(name), handled))
            .SampleAsync(
                async stray =>
                {
                    try
                    {
                        _ = await harness.CallAsync(WriterPath, stray.Handled ? WriterInterface : AtSpiNames.AccessibleInterface, stray.Member, static _ => true).WaitAsync(Wait);
                        return false;
                    }
                    catch (DBusErrorException)
                    {
                        return AtSpiObjectHandler.Path == AtSpiNames.ObjectPrefix;
                    }
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Verifies any change, to any element or none, is announced without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyChange_IsApplied()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);
        var ids = Gen.Int[-1, ScriptedAccessibleTree.ButtonId + 1];

        Gen.Select(Gen.Enum<AccessibleChangeKind>(), ids, ids, ids, Texts.Null(), static (kind, node, before, after, message) => new Change(kind, node, before, after, message))
            .Sample(
                change =>
                {
                    var applied = new AccessibleChange(change.Kind, change.Node, tree.Get(change.Before), tree.Get(change.After)) { Message = change.Message };
                    AtSpiChanges.Apply(applied, tree, harness.Emitter);
                    return tree.RootId == ScriptedAccessibleTree.ApplicationId;
                },
                iter: FuzzCounts.Iterations,
                threads: 1);
    }

    /// <summary>Lists the methods of one interface as things to call.</summary>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="methods">The methods.</param>
    /// <returns>The calls.</returns>
    private static IEnumerable<Asked> Methods(string interfaceName, Dictionary<string, AtSpiMethod> methods) =>
        methods.Keys.Select(name => new Asked(interfaceName, name, false));

    /// <summary>Lists the properties of one interface as things to ask for.</summary>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="properties">The properties.</param>
    /// <returns>The calls.</returns>
    private static IEnumerable<Asked> Properties(string interfaceName, Dictionary<string, AtSpiProperty> properties) =>
        properties.Keys.Select(name => new Asked(interfaceName, name, true));

    /// <summary>Makes a call and accepts either a reply or a refusal, but no silence.</summary>
    /// <param name="harness">The bus and handler.</param>
    /// <param name="path">The element.</param>
    /// <param name="asked">What to call.</param>
    /// <param name="values">The numbers given.</param>
    /// <returns>A task representing the call.</returns>
    private static async Task Answered(AtSpiHandlerHarness harness, string path, Asked asked, int[] values)
    {
        try
        {
            var call = asked.IsProperty
                ? harness.CallAsync(
                    path,
                    AtSpiNames.PropertiesInterface,
                    "Get",
                    "ss",
                    (ref DBusMessageWriter writer) =>
                    {
                        writer.WriteString(asked.Interface);
                        writer.WriteString(asked.Name);
                    },
                    static _ => true)
                : harness.CallAsync(
                    path,
                    asked.Interface,
                    asked.Name,
                    FourNumbers,
                    (ref DBusMessageWriter writer) =>
                    {
                        foreach (var value in values)
                        {
                            writer.WriteInt32(value);
                        }
                    },
                    static _ => true);
            _ = await call.WaitAsync(Wait);
        }
        catch (DBusErrorException)
        {
            // Arguments of the wrong kind, and elements that lack an interface, are refused with an error reply.
        }
    }

    /// <summary>Asks the writing handler for one kind of reply.</summary>
    /// <typeparam name="T">What the reply holds.</typeparam>
    /// <param name="harness">The bus and handler.</param>
    /// <param name="member">Which reply.</param>
    /// <param name="reader">Reads it.</param>
    /// <returns>What it held.</returns>
    private static Task<T> Ask<T>(AtSpiHandlerHarness harness, string member, Func<DBusMessage, T> reader) =>
        harness.CallAsync(WriterPath, WriterInterface, member, reader).WaitAsync(Wait);

    /// <summary>Answers one call with the writer its member names.</summary>
    /// <param name="session">The session.</param>
    /// <param name="request">The call.</param>
    /// <param name="given">What to write.</param>
    private static void Write(AtSpiSession session, DBusRequest request, Given given)
    {
        var call = new AtSpiCall(session, session.Tree.Get(ScriptedAccessibleTree.ApplicationId)!, request);
        switch (request.Message.Member)
        {
            case nameof(AtSpiCall.ReplyString):
            {
                call.ReplyString(given.Text);
                break;
            }

            case nameof(AtSpiCall.ReplyInt32):
            {
                call.ReplyInt32(given.Number);
                break;
            }

            case nameof(AtSpiCall.ReplyUInt32):
            {
                call.ReplyUInt32((uint)given.Number);
                break;
            }

            case nameof(AtSpiCall.ReplyBool):
            {
                call.ReplyBool(given.Number > 0);
                break;
            }

            case nameof(AtSpiCall.ReplyReference):
            {
                call.ReplyReference(given.Number);
                break;
            }

            case nameof(AtSpiCall.ReplyStringMap):
            {
                call.ReplyStringMap(new Dictionary<string, string>(StringComparer.Ordinal) { [given.Text] = given.Text });
                break;
            }

            case nameof(AtSpiWire.WriteReference):
            {
                WriteWith(request, "(so)", (ref DBusMessageWriter writer) => AtSpiWire.WriteReference(ref writer, session, given.Number));
                break;
            }

            case nameof(AtSpiWire.WriteRectangle):
            {
                WriteWith(
                    request,
                    "(iiii)",
                    (ref DBusMessageWriter writer) => AtSpiWire.WriteRectangle(ref writer, given.Number, given.Number, given.Number, given.Number));
                break;
            }

            default:
            {
                call.ReplyUnknownMethod();
                break;
            }
        }
    }

    /// <summary>Replies with what a writer writes.</summary>
    /// <param name="request">The call.</param>
    /// <param name="signature">The kind of the reply.</param>
    /// <param name="arguments">Writes it.</param>
    private static void WriteWith(DBusRequest request, string signature, WriteCallArguments arguments)
    {
        var writer = request.CreateReplyWriter(signature);
        try
        {
            arguments(ref writer);
            request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>A call to a path that is no element.</summary>
    /// <param name="Member">The member named.</param>
    /// <param name="Handled">Whether it goes through the object handler.</param>
    private sealed record Stray(string Member, bool Handled);

    /// <summary>A member or property to call.</summary>
    /// <param name="Interface">The interface.</param>
    /// <param name="Name">The name.</param>
    /// <param name="IsProperty">Whether it is a property.</param>
    private sealed record Asked(string Interface, string Name, bool IsProperty);

    /// <summary>One generated call.</summary>
    /// <param name="Member">Which member.</param>
    /// <param name="Node">Which element.</param>
    /// <param name="Values">The numbers given.</param>
    private sealed record Call(int Member, int Node, int[] Values);

    /// <summary>What a reply is to hold.</summary>
    /// <param name="Text">A text.</param>
    /// <param name="Number">A number.</param>
    private sealed record Given(string Text, int Number);

    /// <summary>One generated change.</summary>
    /// <param name="Kind">The kind.</param>
    /// <param name="Node">The element named.</param>
    /// <param name="Before">The element as it was.</param>
    /// <param name="After">The element as it is.</param>
    /// <param name="Message">The words announced.</param>
    private sealed record Change(AccessibleChangeKind Kind, int Node, int Before, int After, string? Message);
}
