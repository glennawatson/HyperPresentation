// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// The numbers and names of the D-Bus wire protocol, from the D-Bus specification. The names of the bus, its errors and its standard
/// interfaces are public; the layout of a header is the message reader's and writer's own, and stays constant for their
/// <see langword="case"/> labels.
/// </summary>
public static class DBusProtocol
{
    /// <summary>The name of the bus itself.</summary>
    public static readonly string BusName = "org.freedesktop.DBus";

    /// <summary>The object path of the bus itself.</summary>
    public static readonly string BusPath = "/org/freedesktop/DBus";

    /// <summary>The interface of the bus itself.</summary>
    public static readonly string BusInterface = "org.freedesktop.DBus";

    /// <summary>The interface that describes an object.</summary>
    public static readonly string IntrospectableInterface = "org.freedesktop.DBus.Introspectable";

    /// <summary>The method that describes an object.</summary>
    public static readonly string IntrospectMethod = "Introspect";

    /// <summary>The error for a method an object does not have.</summary>
    public static readonly string UnknownMethodError = "org.freedesktop.DBus.Error.UnknownMethod";

    /// <summary>The error for an object that does not exist.</summary>
    public static readonly string UnknownObjectError = "org.freedesktop.DBus.Error.UnknownObject";

    /// <summary>The error for a call that failed.</summary>
    public static readonly string FailedError = "org.freedesktop.DBus.Error.Failed";

    /// <summary>The signature of a body that is one string.</summary>
    public static readonly string StringSignature = "s";

    /// <summary>The first byte of a message whose numbers are little-endian.</summary>
    internal const byte LittleEndian = (byte)'l';

    /// <summary>The first byte of a message whose numbers are big-endian.</summary>
    internal const byte BigEndian = (byte)'B';

    /// <summary>The version of the protocol, the fourth byte of every message.</summary>
    internal const byte Version = 1;

    /// <summary>The flag on a call that asks for no reply.</summary>
    internal const byte NoReplyExpected = 1;

    /// <summary>The length of the fixed part of a header, up to the length of its fields.</summary>
    internal const int FixedHeaderLength = 16;

    /// <summary>Where the version is in a header.</summary>
    internal const int VersionOffset = 3;

    /// <summary>Where the length of the body is in a header.</summary>
    internal const int BodyLengthOffset = 4;

    /// <summary>Where the serial is in a header.</summary>
    internal const int SerialOffset = 8;

    /// <summary>Where the length of the header fields is in a header.</summary>
    internal const int FieldsLengthOffset = 12;

    /// <summary>The longest message the specification allows: 128 MiB.</summary>
    internal const int MaxMessageLength = 134_217_728;

    /// <summary>The alignment of 16 bit numbers.</summary>
    internal const int ShortAlignment = 2;

    /// <summary>The alignment of 32 bit numbers, booleans, string lengths and array lengths.</summary>
    internal const int IntAlignment = 4;

    /// <summary>The alignment of 64 bit numbers, structures and dictionary entries; the body also starts on it.</summary>
    internal const int StructAlignment = 8;

    /// <summary>The header field that holds the object path.</summary>
    internal const byte PathField = 1;

    /// <summary>The header field that holds the interface.</summary>
    internal const byte InterfaceField = 2;

    /// <summary>The header field that holds the member.</summary>
    internal const byte MemberField = 3;

    /// <summary>The header field that holds the name of an error.</summary>
    internal const byte ErrorNameField = 4;

    /// <summary>The header field that holds the serial a reply answers.</summary>
    internal const byte ReplySerialField = 5;

    /// <summary>The header field that holds the destination.</summary>
    internal const byte DestinationField = 6;

    /// <summary>The header field that holds the sender, which the bus sets.</summary>
    internal const byte SenderField = 7;

    /// <summary>The header field that holds the signature of the body.</summary>
    internal const byte SignatureField = 8;
}
