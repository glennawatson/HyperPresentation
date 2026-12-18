// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Shows the pointer as a picture of the cursor theme, on a surface of its own.</summary>
/// <param name="connection">The compositor connection.</param>
/// <param name="theme">The cursor theme.</param>
[DebuggerDisplay("WaylandThemeCursor: surface {_surface}")]
internal sealed class WaylandThemeCursor(WaylandConnection connection, XcursorTheme theme) : IDisposable
{
    /// <summary>The wl_pointer.set_cursor request.</summary>
    private const int SetCursor = 0;

    /// <summary>The pictures already given to the compositor. Each is kept, as the compositor may still be reading it.</summary>
    private readonly Dictionary<CursorKey, Picture?> _pictures = [];

    /// <summary>The surface the pointer is drawn on.</summary>
    private uint _surface;

    /// <summary>The shared memory global.</summary>
    private uint _shm;

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var picture in _pictures.Values)
        {
            picture?.Pool.Dispose();
        }

        _pictures.Clear();
    }

    /// <summary>Takes what is needed to draw a pointer.</summary>
    /// <param name="surface">A surface for the pointer alone.</param>
    /// <param name="shm">The shared memory global.</param>
    internal void Attach(uint surface, uint shm)
    {
        _surface = surface;
        _shm = shm;
    }

    /// <summary>Shows a cursor over the window, once attached.</summary>
    /// <param name="pointer">The pointer object.</param>
    /// <param name="enterSerial">The serial of the pointer entering the window.</param>
    /// <param name="cursor">The cursor.</param>
    /// <param name="scale">Device pixels for each of the compositor's units.</param>
    internal void Show(uint pointer, uint enterSerial, PointerCursor cursor, double scale)
    {
        var key = new CursorKey(cursor, Math.Max(1, (int)Math.Ceiling(scale)));
        ref var made = ref CollectionsMarshal.GetValueRefOrAddDefault(_pictures, key, out var known);
        if (!known)
        {
            made = Make(key);
        }

        var picture = made;

        if (picture is null)
        {
            return;
        }

        var writer = connection.Writer;
        writer.Begin(pointer, SetCursor);
        writer.WriteUInt(enterSerial);
        writer.WriteUInt(_surface);
        writer.WriteInt(picture.HotX);
        writer.WriteInt(picture.HotY);
        writer.End();
        writer.Begin(_surface, WaylandProtocol.SurfaceSetBufferScale);
        writer.WriteInt(picture.Scale);
        writer.End();
        writer.Begin(_surface, WaylandProtocol.SurfaceAttach);
        writer.WriteUInt(picture.Pool.BufferId(0));
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.End();
        writer.Begin(_surface, WaylandProtocol.SurfaceDamageBuffer);
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.WriteInt(picture.Pool.Width);
        writer.WriteInt(picture.Pool.Height);
        writer.End();
        writer.Begin(_surface, WaylandProtocol.SurfaceCommit);
        writer.End();
        connection.Flush();
    }

    /// <summary>Gives the compositor the picture of a cursor.</summary>
    /// <param name="key">The cursor and scale.</param>
    /// <returns>The picture, or <see langword="null"/> when the theme has none.</returns>
    private Picture? Make(in CursorKey key)
    {
        if (theme.Load(key.Cursor, key.Scale) is not { } image)
        {
            return null;
        }

        // A buffer's size must divide by its scale, or the compositor ends the connection.
        var scale = image.Width % key.Scale == 0 && image.Height % key.Scale == 0 ? key.Scale : 1;
        var pool = new WaylandShmPool(connection, _shm, image.Width, image.Height);
        image.Pixels.CopyTo(pool.Pixels(0));
        return new(pool, scale, image.HotX / scale, image.HotY / scale);
    }

    /// <summary>A cursor at one scale.</summary>
    /// <param name="Cursor">The cursor.</param>
    /// <param name="Scale">The whole scale.</param>
    private readonly record struct CursorKey(PointerCursor Cursor, int Scale);

    /// <summary>A picture the compositor holds.</summary>
    /// <param name="Pool">Its memory.</param>
    /// <param name="Scale">The scale of its buffer.</param>
    /// <param name="HotX">The hot spot across, in the compositor's units.</param>
    /// <param name="HotY">The hot spot down, in the compositor's units.</param>
    private sealed record Picture(WaylandShmPool Pool, int Scale, int HotX, int HotY);
}
