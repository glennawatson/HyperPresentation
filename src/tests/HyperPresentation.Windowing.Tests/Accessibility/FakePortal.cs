// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Stands in for the desktop portal's file chooser on a private bus: records the request, answers the call and sends the response signal.</summary>
[DebuggerDisplay("FakePortal: {Calls.Count} calls")]
internal sealed class FakePortal : IPathMethodHandler
{
    /// <summary>The well known name of the portal.</summary>
    internal const string PortalName = "org.freedesktop.portal.Desktop";

    /// <summary>The prefix of the path of a request, before the sender and the token.</summary>
    private const string RequestPrefix = "/org/freedesktop/portal/desktop/request/";

    /// <summary>The connection the portal is on.</summary>
    private readonly DBusConnection _connection;

    /// <summary>What the portal does with a request.</summary>
    private readonly PortalAnswer _answer;

    /// <summary>The requests received, oldest first.</summary>
    private readonly List<PortalCall> _calls = [];

    /// <summary>Initializes a new instance of the <see cref="FakePortal"/> class.</summary>
    /// <param name="connection">The connection the portal is on.</param>
    /// <param name="answer">What the portal does with a request.</param>
    private FakePortal(DBusConnection connection, PortalAnswer answer)
    {
        _connection = connection;
        _answer = answer;
    }

    /// <summary>Gets the object path of the portal.</summary>
    public string Path => "/org/freedesktop/portal/desktop";

    /// <inheritdoc/>
    public bool HandlesChildPaths => false;

    /// <summary>Gets the requests received, oldest first.</summary>
    internal IReadOnlyList<PortalCall> Calls => _calls;

    /// <inheritdoc/>
    public ValueTask HandleMethodAsync(MethodContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var request = context.Request;
        var call = ReadCall(request.MemberAsString ?? string.Empty, request.GetBodyReader());
        _calls.Add(call);
        var sender = (request.SenderAsString ?? string.Empty).TrimStart(':').Replace('.', '_');
        var requestPath = $"{RequestPrefix}{sender}/{call.Token}";
        using (var reply = context.CreateReplyWriter("o"))
        {
            reply.WriteObjectPath(requestPath);
            context.Reply(reply.CreateMessage());
        }

        if (_answer.Kind != PortalAnswerKind.Silent)
        {
            SendResponse(requestPath);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>Starts the portal on a connection and takes its name.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="answer">What the portal does with a request.</param>
    /// <returns>The portal.</returns>
    internal static async Task<FakePortal> StartAsync(DBusConnection connection, PortalAnswer answer)
    {
        await AccessibilityBusFixture.WaitUntilFreeAsync(connection, PortalName).ConfigureAwait(false);
        var portal = new FakePortal(connection, answer);
        connection.AddMethodHandler(portal);
        await connection.RequestNameAsync(PortalName, RequestNameOptions.None).ConfigureAwait(false);
        return portal;
    }

    /// <summary>Reads the arguments of a call to open or save a file.</summary>
    /// <param name="member">The method called.</param>
    /// <param name="reader">The arguments.</param>
    /// <returns>The call.</returns>
    private static PortalCall ReadCall(string member, Reader reader)
    {
        var parent = reader.ReadString();
        var title = reader.ReadString();
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        var filters = new List<PortalFilter>();
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var key = reader.ReadString();
            if (key == "filters")
            {
                ReadFilters(ref reader, filters);
                continue;
            }

            var value = reader.ReadVariantValue();
            options[key] = value.Type switch
            {
                VariantValueType.String => value.GetString(),
                VariantValueType.Bool => value.GetBool().ToString(),
                _ => value.Type.ToString(),
            };
        }

        return new(member, parent, title, options, filters);
    }

    /// <summary>Reads the kinds of file of the chooser, which the library cannot read as a variant.</summary>
    /// <param name="reader">The arguments, positioned at the variant.</param>
    /// <param name="filters">Receives the kinds of file.</param>
    private static void ReadFilters(ref Reader reader, List<PortalFilter> filters)
    {
        _ = reader.ReadSignature();
        var all = reader.ReadArrayStart(DBusType.Struct);
        while (reader.HasNext(all))
        {
            reader.AlignStruct();
            var name = reader.ReadString();
            var patterns = new List<string>();
            var list = reader.ReadArrayStart(DBusType.Struct);
            while (reader.HasNext(list))
            {
                reader.AlignStruct();
                _ = reader.ReadUInt32();
                patterns.Add(reader.ReadString());
            }

            filters.Add(new(name, [.. patterns]));
        }
    }

    /// <summary>Sends the signal that carries the user's choice.</summary>
    /// <param name="requestPath">The path of the request.</param>
    private void SendResponse(string requestPath)
    {
        var writer = _connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null!, requestPath, "org.freedesktop.portal.Request", "Response", "ua{sv}");
            writer.WriteUInt32(_answer.Kind == PortalAnswerKind.Cancelled ? 1U : 0U);
            var dictionary = writer.WriteDictionaryStart();
            if (_answer.Kind == PortalAnswerKind.Chosen)
            {
                writer.WriteDictionaryEntryStart();
                writer.WriteString("uris");
                writer.WriteVariant(VariantValue.Array(_answer.Uris));
            }

            writer.WriteDictionaryEnd(dictionary);
            _ = _connection.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
