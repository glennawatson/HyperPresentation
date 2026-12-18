// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Routes a request from a screen reader to the interface that answers it.</summary>
public static class AtSpiDispatcher
{
    /// <summary>The error for an element that no longer exists.</summary>
    private const string UnknownObjectError = "org.freedesktop.DBus.Error.UnknownObject";

    /// <summary>The error for a request whose arguments are wrong.</summary>
    private const string InvalidArgsError = "org.freedesktop.DBus.Error.InvalidArgs";

    /// <summary>The properties method that reads one property.</summary>
    private const string GetMember = "Get";

    /// <summary>The properties method that reads all the properties of an interface.</summary>
    private const string GetAllMember = "GetAll";

    /// <summary>The member that writes a property.</summary>
    private const string SetMember = "Set";

    /// <summary>Answers a request.</summary>
    /// <param name="session">The server.</param>
    /// <param name="request">The request.</param>
    public static void Handle(AtSpiSession session, DBusRequest request)
    {
        var message = request.Message;
        if (!AtSpiPaths.TryParse(message.Path, session.RootId, out var id) || session.Tree.Get(id) is not { } node)
        {
            request.ReplyError(UnknownObjectError, "There is no such element.");
            return;
        }

        var call = new AtSpiCall(session, node, request);
        var reader = message.GetBodyReader();

        // A call with no interface has an empty one, which matches no interface's methods.
        var interfaceName = message.Interface;
        var member = message.Member;
        if (interfaceName == AtSpiNames.PropertiesInterface)
        {
            HandleProperties(call, member, ref reader);
        }
        else if (AtSpiInterfaces.TryGetMethod(interfaceName, member, out var method) && Offers(node, session.RootId, interfaceName))
        {
            method(call, ref reader);
        }
        else
        {
            request.ReplyUnknownMethod();
        }
    }

    /// <summary>Checks that an element offers an interface.</summary>
    /// <param name="node">The element.</param>
    /// <param name="rootId">The number of the application element.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <returns>Whether it does.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Offers(AccessibleNode node, int rootId, string interfaceName) =>
        AtSpiAccessibleMethods.InterfacesOf(node, rootId).Contains(interfaceName);

    /// <summary>Answers a request on the standard properties interface.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name.</param>
    /// <param name="reader">The arguments.</param>
    private static void HandleProperties(in AtSpiCall call, string member, ref DBusMessageReader reader)
    {
        var interfaceName = reader.ReadString();
        if (member == GetMember)
        {
            ReplyProperty(call, interfaceName, reader.ReadString());
        }
        else if (member == GetAllMember)
        {
            ReplyAllProperties(call, interfaceName);
        }
        else if (member == SetMember && interfaceName == AtSpiNames.ValueInterface && reader.ReadString() == AtSpiValueMethods.CurrentValueProperty)
        {
            SetCurrentValue(call, reader.ReadVariantDouble());
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Sets an element's number, which is the one property a reader may write.</summary>
    /// <param name="call">The call.</param>
    /// <param name="value">The number.</param>
    private static void SetCurrentValue(in AtSpiCall call, double value)
    {
        if (!call.Session.Tree.SetValue(call.Node.Id, value))
        {
            call.Request.ReplyError(InvalidArgsError, "The value cannot be set.");
            return;
        }

        using var writer = call.Request.CreateReplyWriter(string.Empty);
        call.Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with one property.</summary>
    /// <param name="call">The request.</param>
    /// <param name="interfaceName">The interface the property belongs to.</param>
    /// <param name="name">The property's name.</param>
    private static void ReplyProperty(in AtSpiCall call, string interfaceName, string name)
    {
        if (!AtSpiInterfaces.TryGetProperty(interfaceName, name, out var property))
        {
            call.Request.ReplyError(InvalidArgsError, "There is no such property.");
            return;
        }

        var writer = call.Request.CreateReplyWriter("v");
        try
        {
            property(call, ref writer);
            call.Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with every property of an interface.</summary>
    /// <param name="call">The request.</param>
    /// <param name="interfaceName">The interface.</param>
    private static void ReplyAllProperties(in AtSpiCall call, string interfaceName)
    {
        var writer = call.Request.CreateReplyWriter("a{sv}");
        try
        {
            var start = writer.WriteDictionaryStart();
            foreach (var (name, property) in AtSpiInterfaces.GetProperties(interfaceName))
            {
                writer.WriteDictionaryEntryStart();
                writer.WriteString(name);
                property(call, ref writer);
            }

            writer.WriteDictionaryEnd(start);
            call.Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
