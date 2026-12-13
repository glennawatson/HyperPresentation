// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Receives every request to an element of the tree, under <c>/org/a11y/atspi/accessible</c>, and hands it to the dispatcher.</summary>
[DebuggerDisplay("AtSpiObjectHandler: {Path}")]
internal sealed class AtSpiObjectHandler
{
    /// <summary>The start of an introspection document, with the interface that describes the object.</summary>
    private static readonly byte[] IntrospectionStart =
        """
        <!DOCTYPE node PUBLIC "-//freedesktop//DTD D-BUS Object Introspection 1.0//EN"
        "http://www.freedesktop.org/standards/dbus/1.0/introspect.dtd">
        <node>
        <interface name="org.freedesktop.DBus.Introspectable"><method name="Introspect"><arg type="s" name="xml_data" direction="out"/></method></interface>

        """u8.ToArray();

    /// <summary>The end of an introspection document.</summary>
    private static readonly byte[] IntrospectionEnd = "</node>\n"u8.ToArray();

    /// <summary>The server the requests are for.</summary>
    private readonly AtSpiSession _session;

    /// <summary>Initializes a new instance of the <see cref="AtSpiObjectHandler"/> class.</summary>
    /// <param name="session">The server the requests are for.</param>
    internal AtSpiObjectHandler(AtSpiSession session) => _session = session;

    /// <summary>Gets the path under which every element is served.</summary>
    internal static string Path => AtSpiNames.ObjectPrefix;

    /// <summary>Answers the calls to every element on a connection.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="session">The server the requests are for.</param>
    internal static void Serve(DBusConnection connection, AtSpiSession session)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var handler = new AtSpiObjectHandler(session);
        connection.AddMethodHandler(Path, true, handler.Handle);
    }

    /// <summary>Answers one request.</summary>
    /// <param name="request">The request.</param>
    internal void Handle(DBusRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.IsIntrospection)
        {
            ReplyIntrospection(request);
            return;
        }

        try
        {
            AtSpiDispatcher.Handle(_session, request);
        }
        catch (Exception ex)
        {
            // One request that goes wrong must not close the connection, which would silence the app for every screen reader.
            LogMessages.Failed(_session.Logger, ex, $"The AT-SPI request {request.Message.Interface}.{request.Message.Member}");
            if (!request.ReplySent)
            {
                request.ReplyError(DBusProtocol.FailedError, ex.Message);
            }
        }
    }

    /// <summary>Describes the interfaces of the element a request is for.</summary>
    /// <param name="request">The request.</param>
    private void ReplyIntrospection(DBusRequest request)
    {
        if (!AtSpiPaths.TryParse(request.Message.Path, _session.RootId, out var id) || _session.Tree.Get(id) is not { } node)
        {
            request.ReplyError(DBusProtocol.UnknownObjectError, "There is no such element.");
            return;
        }

        var names = AtSpiAccessibleMethods.InterfacesOf(node, _session.RootId);
        names.Add(AtSpiNames.PropertiesInterface);
        var length = IntrospectionStart.Length + IntrospectionEnd.Length;
        foreach (var name in names)
        {
            length += AtSpiIntrospection.Describe(name).Length;
        }

        var xml = ArrayPool<byte>.Shared.Rent(length);
        var writer = request.CreateReplyWriter(DBusProtocol.StringSignature);
        try
        {
            IntrospectionStart.CopyTo(xml, 0);
            var written = IntrospectionStart.Length;
            foreach (var name in names)
            {
                var described = AtSpiIntrospection.Describe(name).Span;
                described.CopyTo(xml.AsSpan(written));
                written += described.Length;
            }

            IntrospectionEnd.CopyTo(xml, written);
            writer.WriteString(xml.AsSpan(0, length));
            request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
            ArrayPool<byte>.Shared.Return(xml);
        }
    }
}
