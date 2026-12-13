// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>One request from a screen reader to one element, with the helpers that write the replies.</summary>
[System.Diagnostics.DebuggerDisplay("AtSpiCall: element {Node.Id}")]
public readonly ref struct AtSpiCall
{
    /// <summary>Initializes a new instance of the <see cref="AtSpiCall"/> struct.</summary>
    /// <param name="session">The server the request came to.</param>
    /// <param name="node">The element the request is for.</param>
    /// <param name="request">The D-Bus call, which is answered once.</param>
    public AtSpiCall(AtSpiSession session, AccessibleNode node, DBusRequest request)
    {
        Session = session;
        Node = node;
        Request = request;
    }

    /// <summary>Gets the server the request came to.</summary>
    public AtSpiSession Session { get; }

    /// <summary>Gets the element the request is for.</summary>
    public AccessibleNode Node { get; }

    /// <summary>Gets the D-Bus call.</summary>
    public DBusRequest Request { get; }

    /// <summary>Replies with a string.</summary>
    /// <param name="value">The string.</param>
    public void ReplyString(string value)
    {
        using var writer = Request.CreateReplyWriter("s");
        writer.WriteString(value);
        Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a 32 bit number.</summary>
    /// <param name="value">The number.</param>
    public void ReplyInt32(int value)
    {
        using var writer = Request.CreateReplyWriter("i");
        writer.WriteInt32(value);
        Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with an unsigned 32 bit number.</summary>
    /// <param name="value">The number.</param>
    public void ReplyUInt32(uint value)
    {
        using var writer = Request.CreateReplyWriter("u");
        writer.WriteUInt32(value);
        Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a boolean.</summary>
    /// <param name="value">The value.</param>
    public void ReplyBool(bool value)
    {
        using var writer = Request.CreateReplyWriter("b");
        writer.WriteBool(value);
        Request.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with a reference to an element.</summary>
    /// <param name="id">The element's number, or -1 for no element.</param>
    public void ReplyReference(int id)
    {
        var writer = Request.CreateReplyWriter("(so)");
        try
        {
            AtSpiWire.WriteReference(ref writer, Session, id);
            Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with a string to string map.</summary>
    /// <param name="map">The map.</param>
    public void ReplyStringMap(IReadOnlyDictionary<string, string> map)
    {
        var writer = Request.CreateReplyWriter("a{ss}");
        try
        {
            AtSpiWire.WriteStringMap(ref writer, map);
            Request.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with an error that says the request is not understood.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReplyUnknownMethod() => Request.ReplyUnknownMethod();
}
