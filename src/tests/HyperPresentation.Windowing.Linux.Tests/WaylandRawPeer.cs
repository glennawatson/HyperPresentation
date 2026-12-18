// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A Wayland connection joined to a bare socket that speaks no protocol, so a test can send it broken or cut-short data.</summary>
[DebuggerDisplay("WaylandRawPeer: {_folder}")]
internal sealed class WaylandRawPeer : IDisposable
{
    /// <summary>The folder that holds the socket.</summary>
    private readonly string _folder;

    /// <summary>The socket the connection was made to.</summary>
    private readonly Socket _listener;

    /// <summary>Initializes a new instance of the <see cref="WaylandRawPeer"/> class, connecting through <c>WAYLAND_DISPLAY</c>.</summary>
    /// <exception cref="InvalidOperationException">The connection could not reach the socket.</exception>
    internal WaylandRawPeer()
    {
        _folder = Directory.CreateTempSubdirectory("hp-wayland-").FullName;
        var path = Path.Combine(_folder, "socket");
        _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        _listener.Bind(new UnixDomainSocketEndPoint(path));
        _listener.Listen(1);
        using (new EnvironmentVariableScope("WAYLAND_DISPLAY", path))
        {
            Connection = WaylandConnection.TryConnect() ?? throw new InvalidOperationException("The bare socket could not be reached.");
        }

        Peer = new(_listener.Accept());
    }

    /// <summary>Gets the connection under test.</summary>
    internal WaylandConnection Connection { get; }

    /// <summary>Gets the other end of the connection.</summary>
    internal WaylandTestSocket Peer { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Connection.Dispose();
        Peer.Dispose();
        _listener.Dispose();
        Directory.Delete(_folder, true);
    }
}
