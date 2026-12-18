// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Presses keys on the compositor's seat through KWin's <c>org_kde_kwin_fake_input</c> protocol, as a keyboard would.</summary>
[DebuggerDisplay("FakeInputKeyboard: {_keyboard}")]
internal sealed class FakeInputKeyboard : IDisposable
{
    /// <summary>The interface KWin offers.</summary>
    private const string Interface = "org_kde_kwin_fake_input";

    /// <summary>The first version with keyboard keys.</summary>
    private const int Version = 4;

    /// <summary>The <c>wl_display</c> object.</summary>
    private const uint Display = 1;

    /// <summary>The <c>wl_display.get_registry</c> request.</summary>
    private const int GetRegistry = 1;

    /// <summary>The <c>org_kde_kwin_fake_input.keyboard_key</c> request.</summary>
    private const int KeyboardKey = 10;

    /// <summary>How long one wait for events takes.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>The connection.</summary>
    private readonly WaylandConnection _connection;

    /// <summary>Wakes the connection's wait.</summary>
    private readonly EventWake _wake = new();

    /// <summary>The bound fake input object.</summary>
    private uint _keyboard;

    /// <summary>The registry object.</summary>
    private uint _registry;

    /// <summary>The callback that says the globals have been listed.</summary>
    private uint _listed;

    /// <summary>Whether they have been.</summary>
    private bool _synced;

    /// <summary>The fake input global, or 0.</summary>
    private uint _global;

    /// <summary>Initializes a new instance of the <see cref="FakeInputKeyboard"/> class.</summary>
    /// <param name="connection">The connection it takes over.</param>
    private FakeInputKeyboard(WaylandConnection connection) => _connection = connection;

    /// <inheritdoc/>
    public void Dispose()
    {
        _connection.Dispose();
        _wake.Dispose();
    }

    /// <summary>Connects and binds the fake input of the compositor the environment names.</summary>
    /// <param name="cancellationToken">Bounds the wait for the globals.</param>
    /// <returns>The keyboard, or <see langword="null"/> when the compositor offers none.</returns>
    internal static FakeInputKeyboard? TryOpen(CancellationToken cancellationToken)
    {
        if (WaylandConnection.TryConnect() is not { } connection)
        {
            return null;
        }

        var keyboard = new FakeInputKeyboard(connection);
        if (keyboard.TryBind(cancellationToken))
        {
            return keyboard;
        }

        keyboard.Dispose();
        return null;
    }

    /// <summary>Presses or releases a key.</summary>
    /// <param name="code">The evdev key code.</param>
    /// <param name="down">Whether it goes down.</param>
    internal void Key(uint code, bool down)
    {
        _connection.Writer.Begin(_keyboard, KeyboardKey);
        _connection.Writer.WriteUInt(code);
        _connection.Writer.WriteUInt(down ? 1U : 0U);
        _connection.Writer.End();
        _connection.Flush();
    }

    /// <summary>Lists the globals and binds the fake input.</summary>
    /// <param name="cancellationToken">Bounds the wait.</param>
    /// <returns><see langword="true"/> when it was bound.</returns>
    private bool TryBind(CancellationToken cancellationToken)
    {
        _registry = _connection.NewId();
        _connection.Writer.Begin(Display, GetRegistry);
        _connection.Writer.WriteUInt(_registry);
        _connection.Writer.End();
        _listed = _connection.NewId();
        _connection.Writer.Begin(Display, 0);
        _connection.Writer.WriteUInt(_listed);
        _connection.Writer.End();
        _connection.Flush();
        while (!_synced)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = _connection.Pump(PollMilliseconds, _wake, Handle);
        }

        if (_global == 0)
        {
            return false;
        }

        _keyboard = _connection.NewId();
        _connection.Writer.Begin(_registry, 0);
        _connection.Writer.WriteUInt(_global);
        _connection.Writer.WriteString(Interface);
        _connection.Writer.WriteUInt(Version);
        _connection.Writer.WriteUInt(_keyboard);
        _connection.Writer.End();
        _connection.Writer.Begin(_keyboard, 0);
        _connection.Writer.WriteString("HyperPresentation tests");
        _connection.Writer.WriteString("Type at the input method smoke test");
        _connection.Writer.End();
        _connection.Flush();
        return true;
    }

    /// <summary>Handles one event of the connection.</summary>
    /// <param name="reader">The event.</param>
    private void Handle(ref WaylandMessageReader reader)
    {
        var header = reader.Header;
        if (header.ObjectId == _listed)
        {
            _synced = true;
            return;
        }

        if (header.ObjectId != _registry || header.Opcode != 0)
        {
            return;
        }

        var name = reader.ReadUInt();
        if (reader.ReadString() == Interface && reader.ReadUInt() >= Version)
        {
            _global = name;
        }
    }
}
