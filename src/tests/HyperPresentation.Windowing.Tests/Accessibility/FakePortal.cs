// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Stands in for the desktop portal's file chooser on a private bus: records the request, answers the call and sends the response signal.</summary>
[DebuggerDisplay("FakePortal: {Calls.Count} calls")]
internal sealed class FakePortal
{
    /// <summary>The well known name of the portal.</summary>
    internal const string PortalName = "org.freedesktop.portal.Desktop";

    /// <summary>The object path of the portal.</summary>
    private const string PortalPath = "/org/freedesktop/portal/desktop";

    /// <summary>The prefix of the path of a request, before the sender and the token.</summary>
    private const string RequestPrefix = "/org/freedesktop/portal/desktop/request/";

    /// <summary>The signature of a variant that holds a string.</summary>
    private const string StringVariant = "s";

    /// <summary>The signature of a variant that holds a boolean.</summary>
    private const string BoolVariant = "b";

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

    /// <summary>Gets the requests received, oldest first.</summary>
    internal IReadOnlyList<PortalCall> Calls => _calls;

    /// <summary>Starts the portal on a connection and takes its name.</summary>
    /// <param name="connection">The connection that owns the name.</param>
    /// <param name="answer">What the portal does with a request.</param>
    /// <returns>The portal.</returns>
    internal static async Task<FakePortal> StartAsync(DBusConnection connection, PortalAnswer answer)
    {
        await AccessibilityBusFixture.WaitUntilFreeAsync(connection, PortalName).ConfigureAwait(false);
        var portal = new FakePortal(connection, answer);
        connection.AddMethodHandler(PortalPath, false, portal.Handle);
        await BusNames.RequestAsync(connection, PortalName).ConfigureAwait(false);
        return portal;
    }

    /// <summary>Reads the arguments of a call to open or save a file.</summary>
    /// <param name="member">The method called.</param>
    /// <param name="reader">The arguments.</param>
    /// <returns>The call.</returns>
    private static PortalCall ReadCall(string member, DBusMessageReader reader)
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
            var type = reader.ReadSignature();
            if (key == "filters")
            {
                ReadFilters(ref reader, filters);
                continue;
            }

            options[key] = ReadOption(ref reader, type);
        }

        return new(member, parent, title, options, filters);
    }

    /// <summary>Reads an option's value as text: a string as itself, a boolean as true or false, anything else as its signature.</summary>
    /// <param name="reader">The reader, on the value.</param>
    /// <param name="type">The value's signature.</param>
    /// <returns>The text.</returns>
    private static string ReadOption(ref DBusMessageReader reader, string type)
    {
        switch (type)
        {
            case StringVariant:
            {
                return reader.ReadString();
            }

            case BoolVariant:
            {
                return reader.ReadBool().ToString();
            }

            default:
            {
                reader.SkipValue(type);
                return type;
            }
        }
    }

    /// <summary>Reads the kinds of file of the chooser, an array of a name and its patterns.</summary>
    /// <param name="reader">The reader, on the value.</param>
    /// <param name="filters">The kinds of file read so far.</param>
    private static void ReadFilters(ref DBusMessageReader reader, List<PortalFilter> filters)
    {
        var all = reader.ReadArrayStart(DBusProtocol.StructAlignment);
        while (reader.HasNext(all))
        {
            reader.AlignStruct();
            var name = reader.ReadString();
            var patterns = new List<string>();
            var list = reader.ReadArrayStart(DBusProtocol.StructAlignment);
            while (reader.HasNext(list))
            {
                reader.AlignStruct();
                _ = reader.ReadUInt32();
                patterns.Add(reader.ReadString());
            }

            filters.Add(new(name, [.. patterns]));
        }
    }

    /// <summary>Records a request, answers it with the request's path and, unless silent, sends the user's choice.</summary>
    /// <param name="request">The call.</param>
    private void Handle(DBusRequest request)
    {
        var call = ReadCall(request.Message.Member, request.Message.GetBodyReader());
        _calls.Add(call);
        var sender = (request.Message.Sender ?? string.Empty).TrimStart(':').Replace('.', '_');
        var requestPath = $"{RequestPrefix}{sender}/{call.Token}";
        using (var reply = request.CreateReplyWriter("o"))
        {
            reply.WriteObjectPath(requestPath);
            request.Reply(reply.CreateMessage());
        }

        if (_answer.Kind != PortalAnswerKind.Silent)
        {
            SendResponse(requestPath);
        }
    }

    /// <summary>Sends the signal that carries the user's choice.</summary>
    /// <param name="requestPath">The path of the request.</param>
    private void SendResponse(string requestPath)
    {
        using var writer = DBusMessageWriter.Signal(requestPath, "org.freedesktop.portal.Request", "Response", "ua{sv}");
        writer.WriteUInt32(_answer.Kind == PortalAnswerKind.Cancelled ? 1U : 0U);
        var dictionary = writer.WriteDictionaryStart();
        foreach (var key in _answer.OtherKeys)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString(key);
            writer.WriteVariantString(key);
        }

        if (_answer.Kind == PortalAnswerKind.Chosen)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString("uris");
            writer.WriteSignature("as");
            writer.WriteStringArray(_answer.Uris);
        }

        writer.WriteDictionaryEnd(dictionary);
        _ = _connection.TrySend(writer.CreateMessage());
    }
}
