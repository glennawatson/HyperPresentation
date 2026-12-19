// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Brings the window to the front through xdg-activation: the window asks for a token that says which input led to the request, and
/// hands it back. The compositor decides whether to give the window the focus.
/// </summary>
/// <param name="connection">The compositor connection.</param>
[DebuggerDisplay("WaylandActivation: manager {_manager}")]
internal sealed class WaylandActivation(WaylandConnection connection)
{
    /// <summary>The interface of the activation manager.</summary>
    internal const string Interface = "xdg_activation_v1";

    /// <summary>The variable a launcher passes a token to a new program in.</summary>
    internal const string TokenVariable = "XDG_ACTIVATION_TOKEN";

    /// <summary>The xdg_activation_v1.get_activation_token request.</summary>
    private const int GetToken = 1;

    /// <summary>The xdg_activation_v1.activate request.</summary>
    private const int Activate = 2;

    /// <summary>The xdg_activation_token_v1.set_serial request.</summary>
    private const int SetSerial = 0;

    /// <summary>The xdg_activation_token_v1.set_surface request.</summary>
    private const int SetSurface = 2;

    /// <summary>The xdg_activation_token_v1.commit request.</summary>
    private const int CommitToken = 3;

    /// <summary>The xdg_activation_token_v1.destroy request.</summary>
    private const int DestroyToken = 4;

    /// <summary>The activation manager, 0 when the compositor has none.</summary>
    private uint _manager;

    /// <summary>The token being made, 0 when none is.</summary>
    private uint _token;

    /// <summary>The surface to bring forward once the token arrives.</summary>
    private uint _surface;

    /// <summary>Takes the activation manager.</summary>
    /// <param name="manager">The bound manager.</param>
    internal void Attach(uint manager) => _manager = manager;

    /// <summary>Asks for a token to bring the surface forward with. A request already waiting is not repeated.</summary>
    /// <param name="surface">The window's surface.</param>
    /// <param name="seat">The seat, or 0.</param>
    /// <param name="serial">The serial of the latest input.</param>
    internal void Request(uint surface, uint seat, uint serial)
    {
        if (_manager == 0 || _token != 0)
        {
            return;
        }

        _token = connection.NewId();
        _surface = surface;
        var writer = connection.Writer;
        writer.Begin(_manager, GetToken);
        writer.WriteUInt(_token);
        writer.End();
        if (seat != 0)
        {
            writer.Begin(_token, SetSerial);
            writer.WriteUInt(serial);
            writer.WriteUInt(seat);
            writer.End();
        }

        writer.Begin(_token, SetSurface);
        writer.WriteUInt(surface);
        writer.End();
        writer.Begin(_token, CommitToken);
        writer.End();
        connection.Flush();
    }

    /// <summary>Brings a surface forward with a token.</summary>
    /// <param name="token">The token.</param>
    /// <param name="surface">The surface.</param>
    internal void Use(string token, uint surface)
    {
        if (token.Length == 0 || _manager == 0)
        {
            return;
        }

        var writer = connection.Writer;
        writer.Begin(_manager, Activate);
        writer.WriteString(token);
        writer.WriteUInt(surface);
        writer.End();
        connection.Flush();
    }

    /// <summary>Handles the token arriving.</summary>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    /// <returns><see langword="true"/> when the event was the token's.</returns>
    internal bool TryHandle(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (_token == 0 || objectId != _token)
        {
            return false;
        }

        if (opcode == 0)
        {
            var token = reader.ReadString() ?? string.Empty;
            connection.Writer.Begin(_token, DestroyToken);
            connection.Writer.End();
            _token = 0;
            Use(token, _surface);
            connection.Flush();
        }

        return true;
    }
}
