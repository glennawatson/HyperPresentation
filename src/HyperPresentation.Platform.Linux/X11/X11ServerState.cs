// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Tells whether the X11 server is still there.</summary>
internal static class X11ServerState
{
    /// <summary>The bits of a resource id a client numbers itself, as the smallest any X server gives a client.</summary>
    private const int ClientIdBits = 18;

    /// <summary>Tells whether two resource ids were numbered by the same client.</summary>
    /// <param name="other">The id in question.</param>
    /// <param name="window">A window of the client.</param>
    /// <returns><see langword="true"/> when they were.</returns>
    internal static bool IsOwn(nint other, nint window) => (other ^ window) >> ClientIdBits == 0;

    /// <summary>Tells whether a shutdown failed only because there is nothing left to shut.</summary>
    /// <param name="error">The error.</param>
    /// <returns>Whether it has gone.</returns>
    internal static bool IsGone(Exception error) => error is SocketException or ObjectDisposedException;

    /// <summary>Shuts a socket down, which ends every wait on it.</summary>
    /// <param name="socket">The socket.</param>
    internal static void Shut(Socket socket)
    {
        try
        {
            socket.Shutdown(SocketShutdown.Both);
        }
        catch (Exception error) when (IsGone(error))
        {
            // The server closed it first.
        }
    }

    /// <summary>Gives a display's socket without taking it over.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The socket.</returns>
    internal static Socket SocketOf(nint display) => new(new SafeSocketHandle(NativeMethods.XConnectionNumber(display), false));
}
