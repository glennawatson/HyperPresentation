// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Points the process at a different session bus address for a while, and puts the old address back when it ends.</summary>
[DebuggerDisplay("SessionBusAddressScope: {_previous}")]
internal sealed class SessionBusAddressScope : IDisposable
{
    /// <summary>The environment variable that holds the session bus address.</summary>
    private const string SessionBusAddress = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The address before the scope started.</summary>
    private readonly string? _previous = Environment.GetEnvironmentVariable(SessionBusAddress);

    /// <summary>Initializes a new instance of the <see cref="SessionBusAddressScope"/> class.</summary>
    /// <param name="address">The address to use until the scope ends.</param>
    internal SessionBusAddressScope(string address) => Environment.SetEnvironmentVariable(SessionBusAddress, address);

    /// <inheritdoc/>
    public void Dispose() => Environment.SetEnvironmentVariable(SessionBusAddress, _previous);
}
