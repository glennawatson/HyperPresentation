// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>
/// Reads D-Bus server addresses, such as <c>unix:path=/run/user/1000/bus</c>: a list split by semicolons, each a transport and its
/// keys, with values escaped as in a URI. Only Unix sockets are read, by path or abstract name, which is how every Linux bus listens.
/// </summary>
public static class DBusAddress
{
    /// <summary>The environment variable that holds the session bus address.</summary>
    public static readonly string SessionVariable = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The start of an address on a Unix socket.</summary>
    private const string UnixTransport = "unix:";

    /// <summary>The key of a socket's path.</summary>
    private const string PathKey = "path";

    /// <summary>The key of a socket's abstract name.</summary>
    private const string AbstractKey = "abstract";

    /// <summary>Gets the session bus address as the environment gives it now.</summary>
    /// <returns>The address, or <see langword="null"/> when there is no session bus.</returns>
    public static string? Session()
    {
        var address = Environment.GetEnvironmentVariable(SessionVariable);
        return string.IsNullOrEmpty(address) ? null : address;
    }

    /// <summary>Gets the sockets an address names, in the order to try them.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The sockets; empty when the address names none.</returns>
    public static List<UnixDomainSocketEndPoint> EndPoints(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var found = new List<UnixDomainSocketEndPoint>();
        foreach (var entry in address.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (EndPointOf(entry) is { } endPoint)
            {
                found.Add(endPoint);
            }
        }

        return found;
    }

    /// <summary>Gets the socket one entry of an address names.</summary>
    /// <param name="entry">The entry, such as <c>unix:abstract=/tmp/dbus-1,guid=…</c>.</param>
    /// <returns>The socket, or <see langword="null"/> when the entry is not a Unix socket with a path or an abstract name.</returns>
    public static UnixDomainSocketEndPoint? EndPointOf(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!entry.StartsWith(UnixTransport, StringComparison.Ordinal))
        {
            return null;
        }

        foreach (var pair in entry[UnixTransport.Length..].Split(','))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            var key = equals < 0 ? pair : pair[..equals];
            var value = equals < 0 ? string.Empty : Uri.UnescapeDataString(pair[(equals + 1)..]);
            if (key == PathKey)
            {
                return Socket(value);
            }

            if (key == AbstractKey)
            {
                // A leading zero byte makes the name abstract, outside the file system.
                return Socket('\0' + value);
            }
        }

        return null;
    }

    /// <summary>Gets the socket at a path.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The socket, or <see langword="null"/> when the path is empty or longer than a socket's path can be.</returns>
    private static UnixDomainSocketEndPoint? Socket(string path)
    {
        try
        {
            return new(path);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}
