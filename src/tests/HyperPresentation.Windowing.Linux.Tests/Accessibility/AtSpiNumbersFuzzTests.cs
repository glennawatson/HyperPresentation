// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Fuzz tests that hold the AT-SPI and D-Bus names and numbers to the ones their specifications give.</summary>
public sealed class AtSpiNumbersFuzzTests
{
    /// <summary>The prefix of every AT-SPI interface.</summary>
    private const string AtSpi = "org.a11y.atspi.";

    /// <summary><c>ATSPI_ROLE_UNKNOWN</c>.</summary>
    private const int UnknownRole = 67;

    /// <summary><c>ATSPI_ROLE_LANDMARK</c>.</summary>
    private const int LandmarkRole = 110;

    /// <summary>Gets the single bytes that open a D-Bus message, in order.</summary>
    private static string[] FirstBytes { get; } = ["endian", "type", "flags", "version"];

    /// <summary>Gets the names of <c>at-spi2-core</c>'s XML descriptions.</summary>
    private static Name[] AccessibleNames { get; } =
    [
        new(AtSpiNames.BusService, "org.a11y.Bus"),
        new(AtSpiNames.BusInterface, "org.a11y.Bus"),
        new(AtSpiNames.BusPath, "/org/a11y/bus"),
        new(AtSpiNames.GetAddressMethod, "GetAddress"),
        new(AtSpiNames.StatusInterface, "org.a11y.Status"),
        new(AtSpiNames.IsEnabledProperty, "IsEnabled"),
        new(AtSpiNames.ScreenReaderEnabledProperty, "ScreenReaderEnabled"),
        new(AtSpiNames.RegistryService, $"{AtSpi}Registry"),
        new(AtSpiNames.SocketInterface, $"{AtSpi}Socket"),
        new(AtSpiNames.EmbedMethod, "Embed"),
        new(AtSpiNames.ObjectPrefix, "/org/a11y/atspi/accessible"),
        new(AtSpiNames.RootSegment, "root"),
        new(AtSpiNames.RootPath, "/org/a11y/atspi/accessible/root"),
        new(AtSpiNames.NullPath, "/org/a11y/atspi/null"),
        new(AtSpiNames.AccessibleInterface, $"{AtSpi}Accessible"),
        new(AtSpiNames.ApplicationInterface, $"{AtSpi}Application"),
        new(AtSpiNames.ComponentInterface, $"{AtSpi}Component"),
        new(AtSpiNames.ActionInterface, $"{AtSpi}Action"),
        new(AtSpiNames.TextInterface, $"{AtSpi}Text"),
        new(AtSpiNames.DocumentInterface, $"{AtSpi}Document"),
    ];

    /// <summary>Gets the names of the events and of the properties of the application.</summary>
    private static Name[] EventNames { get; } =
    [
        new(AtSpiNames.ObjectEventInterface, $"{AtSpi}Event.Object"),
        new(AtSpiNames.WindowEventInterface, $"{AtSpi}Event.Window"),
        new(AtSpiNames.FocusEventInterface, $"{AtSpi}Event.Focus"),
        new(AtSpiNames.PropertyChangeSignal, "PropertyChange"),
        new(AtSpiNames.AnnouncementSignal, "Announcement"),
        new(AtSpiNames.StateChangedSignal, "StateChanged"),
        new(AtSpiNames.ChildrenChangedSignal, "ChildrenChanged"),
        new(AtSpiNames.TextCaretMovedSignal, "TextCaretMoved"),
        new(AtSpiNames.TextChangedSignal, "TextChanged"),
        new(AtSpiNames.ActivateSignal, "Activate"),
        new(AtSpiNames.DeactivateSignal, "Deactivate"),
        new(AtSpiNames.FocusSignal, "Focus"),
        new(AtSpiNames.EventSignature, "siiva{sv}"),
        new(AtSpiNames.VersionProperty, "Version"),
        new(AtSpiNames.ToolkitName, "HyperPresentation"),
        new(AtSpiNames.ProtocolVersion, "2.1"),
    ];

    /// <summary>Gets the names of the D-Bus specification.</summary>
    private static Name[] BusNames { get; } =
    [
        new(DBusProtocol.BusName, "org.freedesktop.DBus"),
        new(DBusProtocol.BusInterface, "org.freedesktop.DBus"),
        new(DBusProtocol.BusPath, "/org/freedesktop/DBus"),
        new(DBusProtocol.IntrospectableInterface, "org.freedesktop.DBus.Introspectable"),
        new(DBusProtocol.IntrospectMethod, "Introspect"),
        new(AtSpiNames.PropertiesInterface, "org.freedesktop.DBus.Properties"),
        new(DBusProtocol.UnknownMethodError, "org.freedesktop.DBus.Error.UnknownMethod"),
        new(DBusProtocol.UnknownObjectError, "org.freedesktop.DBus.Error.UnknownObject"),
        new(DBusProtocol.FailedError, "org.freedesktop.DBus.Error.Failed"),
        new(DBusProtocol.StringSignature, "s"),
    ];

    /// <summary>Gets the numbers of the D-Bus message header, and the AT-SPI role and coordinate numbers.</summary>
    private static Number[] Numbers { get; } =
    [
        new(DBusProtocol.Version, 1),
        new(DBusProtocol.NoReplyExpected, 1),

        // The header is four bytes, then the body length, the serial and the length of the header fields, each four bytes.
        new(DBusProtocol.VersionOffset, Array.IndexOf(FirstBytes, "version")),
        new(DBusProtocol.BodyLengthOffset, FirstBytes.Length),
        new(DBusProtocol.SerialOffset, FirstBytes.Length + sizeof(uint)),
        new(DBusProtocol.FieldsLengthOffset, FirstBytes.Length + sizeof(uint) + sizeof(uint)),
        new(DBusProtocol.FixedHeaderLength, FirstBytes.Length + sizeof(uint) + sizeof(uint) + sizeof(uint)),
        new(DBusProtocol.ShortAlignment, 1 + 1),
        new(DBusProtocol.MaxMessageLength, 1 << 27),
        new((int)AtSpiRoles.Unknown, UnknownRole),
        new((int)AtSpiRoles.Landmark, LandmarkRole),
        new((int)AtSpiCoordinateType.Screen, 0),
    ];

    /// <summary>Verifies every name is spelt as its specification spells it.</summary>
    [Test]
    public void Names_MatchTheSpecifications()
    {
        Name[] all = [.. AccessibleNames, .. EventNames, .. BusNames];
        Gen.Int[0, all.Length - 1].Sample(at => all[at].Ours == all[at].Specified, iter: FuzzCounts.Iterations);
    }

    /// <summary>Verifies every number is the one its specification gives.</summary>
    [Test]
    public void Numbers_MatchTheSpecifications() =>
        Gen.Int[0, Numbers.Length - 1].Sample(static at => Numbers[at].Ours == Numbers[at].Specified, iter: FuzzCounts.Iterations);

    /// <summary>One copied name.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="Specified">The specification's value.</param>
    private sealed record Name(string Ours, string Specified);

    /// <summary>One copied number.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="Specified">The specification's value.</param>
    private sealed record Number(long Ours, long Specified);
}
