// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Stands in for the desktop's accessibility service on a private bus: <c>org.a11y.Bus</c>, which says where the accessibility bus is and
/// whether assistive technology is on, and the registry, which an application attaches itself to.
/// </summary>
[DebuggerDisplay("FakeAccessibilityServices: {BusAddress}")]
internal sealed class FakeAccessibilityServices
{
    /// <summary>The path of the accessibility service on the session bus.</summary>
    private const string BusPath = "/org/a11y/bus";

    /// <summary>The path of the registry's root object.</summary>
    private const string RootPath = "/org/a11y/atspi/accessible/root";

    /// <summary>The address handed out as the accessibility bus.</summary>
    private readonly string _busAddress;

    /// <summary>The value of the switch that says assistive technology is on.</summary>
    private readonly bool _enabled;

    /// <summary>The request received by the registry, once an application has attached.</summary>
    private readonly TaskCompletionSource<string> _embedded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The name of the desktop an application is seated on, empty when the registry names none.</summary>
    private string _desktop = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="FakeAccessibilityServices"/> class.</summary>
    /// <param name="busAddress">The address handed out as the accessibility bus.</param>
    /// <param name="enabled">Whether assistive technology is on.</param>
    private FakeAccessibilityServices(string busAddress, bool enabled)
    {
        _busAddress = busAddress;
        _enabled = enabled;
    }

    /// <summary>Gets the address that was handed out.</summary>
    internal string BusAddress => _busAddress;

    /// <summary>Gets a task that completes with the unique name of the application that attached to the registry.</summary>
    internal Task<string> Embedded => _embedded.Task;

    /// <summary>Starts the <c>org.a11y.Bus</c> service.</summary>
    /// <param name="connection">The connection that owns the name.</param>
    /// <param name="busAddress">The address handed out as the accessibility bus.</param>
    /// <param name="enabled">Whether assistive technology is on.</param>
    /// <returns>The service.</returns>
    internal static async Task<FakeAccessibilityServices> StartBusServiceAsync(DBusConnection connection, string busAddress, bool enabled)
    {
        var service = new FakeAccessibilityServices(busAddress, enabled);
        connection.AddMethodHandler(BusPath, false, service.Handle);
        await BusNames.RequestAsync(connection, "org.a11y.Bus").ConfigureAwait(false);
        return service;
    }

    /// <summary>Starts the registry.</summary>
    /// <param name="connection">The connection that owns the name.</param>
    /// <returns>The registry.</returns>
    internal static async Task<FakeAccessibilityServices> StartRegistryAsync(DBusConnection connection)
    {
        var registry = new FakeAccessibilityServices(string.Empty, false);
        connection.AddMethodHandler(RootPath, false, registry.Handle);
        await BusNames.RequestAsync(connection, "org.a11y.atspi.Registry").ConfigureAwait(false);
        return registry;
    }

    /// <summary>Names the desktop the registry seats applications on from now.</summary>
    /// <param name="desktop">The desktop's bus name.</param>
    internal void Seat(string desktop) => _desktop = desktop;

    /// <summary>Answers a call to the service or the registry.</summary>
    /// <param name="request">The call.</param>
    private void Handle(DBusRequest request)
    {
        switch (request.Message.Member)
        {
            case "GetAddress":
            {
                using var writer = request.CreateReplyWriter("s");
                writer.WriteString(_busAddress);
                request.Reply(writer.CreateMessage());
                break;
            }

            case "Get":
            {
                using var writer = request.CreateReplyWriter("v");
                writer.WriteVariantBool(_enabled);
                request.Reply(writer.CreateMessage());
                break;
            }

            case "Embed":
            {
                var reader = request.Message.GetBodyReader();
                reader.AlignStruct();
                _ = _embedded.TrySetResult(reader.ReadString());
                using var writer = request.CreateReplyWriter("(so)");
                writer.WriteStructureStart();
                writer.WriteString(_desktop);
                writer.WriteObjectPath(RootPath);
                request.Reply(writer.CreateMessage());
                break;
            }

            default:
            {
                request.ReplyUnknownMethod();
                break;
            }
        }
    }
}
