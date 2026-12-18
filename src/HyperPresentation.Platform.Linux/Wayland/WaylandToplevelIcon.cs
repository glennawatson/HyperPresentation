// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// A toplevel's icon by the <c>xdg_toplevel_icon_v1</c> protocol (<see href="https://wayland.app/protocols/xdg-toplevel-icon-v1"/>):
/// the app's id as the name of its theme icon, and its pixels in shared memory for a compositor that finds no such icon. A compositor
/// without the protocol finds the icon through the app id's desktop entry. The buffers must outlive the icon, so this is disposed with
/// the window.
/// </summary>
[DebuggerDisplay("WaylandToplevelIcon: {_buffers.Count} buffers")]
public sealed class WaylandToplevelIcon : IDisposable
{
    /// <summary>The global's interface name.</summary>
    /// <remarks>Internal: a protocol name the registry code matches, as the other managers' are.</remarks>
    internal const string ManagerInterface = "xdg_toplevel_icon_manager_v1";

    /// <summary>The xdg_toplevel_icon_manager_v1.create_icon request.</summary>
    private const int ManagerCreateIcon = 1;

    /// <summary>The xdg_toplevel_icon_manager_v1.set_icon request.</summary>
    private const int ManagerSetIcon = 2;

    /// <summary>The xdg_toplevel_icon_v1.set_name request.</summary>
    private const int IconSetName = 1;

    /// <summary>The xdg_toplevel_icon_v1.add_buffer request.</summary>
    private const int IconAddBuffer = 2;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>The shared memory pools, one for each image.</summary>
    private readonly List<WaylandShmPool> _buffers = [];

    /// <summary>Writes straight-alpha pixels as the premultiplied ones wl_shm's ARGB8888 holds.</summary>
    /// <param name="straight">The straight-alpha BGRA pixels.</param>
    /// <param name="premultiplied">Receives the premultiplied pixels, at least as long.</param>
    public static void Premultiply(ReadOnlySpan<byte> straight, Span<byte> premultiplied)
    {
        for (var at = 0; at < straight.Length; at += sizeof(uint))
        {
            int alpha = straight[at + AlphaAt];
            for (var channel = 0; channel < AlphaAt; channel++)
            {
                premultiplied[at + channel] = (byte)(((straight[at + channel] * alpha) + (byte.MaxValue >> 1)) / byte.MaxValue);
            }

            premultiplied[at + AlphaAt] = (byte)alpha;
        }
    }

    /// <summary>Makes the icon and sets it on a toplevel; it shows at the surface's next commit.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="manager">The bound manager.</param>
    /// <param name="shm">The bound wl_shm.</param>
    /// <param name="toplevel">The toplevel.</param>
    /// <param name="name">The icon's theme name, which is the app's id.</param>
    /// <param name="data">The data <see cref="WindowIcons"/> reads.</param>
    public void Set(WaylandConnection connection, uint manager, uint shm, uint toplevel, string name, ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var icon = connection.NewId();
        connection.Writer.Begin(manager, ManagerCreateIcon);
        connection.Writer.WriteUInt(icon);
        connection.Writer.End();
        connection.Writer.Begin(icon, IconSetName);
        connection.Writer.WriteString(name);
        connection.Writer.End();
        foreach (var image in WindowIcons.Images(data))
        {
            var pool = new WaylandShmPool(connection, shm, image.Size, image.Size);
            _buffers.Add(pool);
            Premultiply(data.Slice(image.Offset, image.Size * image.Size * sizeof(uint)), pool.Pixels(0));
            connection.Writer.Begin(icon, IconAddBuffer);
            connection.Writer.WriteUInt(pool.BufferId(0));
            connection.Writer.WriteInt(1);
            connection.Writer.End();
        }

        connection.Writer.Begin(manager, ManagerSetIcon);
        connection.Writer.WriteUInt(toplevel);
        connection.Writer.WriteUInt(icon);
        connection.Writer.End();
        connection.Flush();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var pool in _buffers)
        {
            pool.Dispose();
        }

        _buffers.Clear();
    }
}
