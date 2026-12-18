// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The window's side of a drag out of it: finding the window under the pointer, telling it about the drag and giving it the data.</summary>
/// <param name="display">The display.</param>
/// <param name="window">The window the drag starts from.</param>
/// <param name="root">The root window.</param>
/// <param name="atoms">The atoms of the drag and drop protocol.</param>
/// <remarks>
/// Source: the X Drag-and-Drop protocol (XDND) version 5, source side. The pointer is grabbed for the drag. The window under it that has the
/// XdndAware property gets XdndEnter, XdndPosition and XdndLeave, and XdndDrop when the button is let go over a window that accepts. The data
/// is taken from the XdndSelection selection, and XdndFinished ends the drag.
/// </remarks>
[DebuggerDisplay("X11OutgoingDrag: active {IsActive}, over {_target}")]
public sealed class X11OutgoingDrag(nint display, nint window, nint root, X11DropAtoms atoms)
{
    /// <summary>The protocol version offered.</summary>
    private const long Version = 5;

    /// <summary>The shift of the version in the second value of XdndEnter.</summary>
    private const int VersionShift = 24;

    /// <summary>The shift of the left position in the packed position of XdndPosition.</summary>
    private const int PositionShift = 16;

    /// <summary>The number of values in a client message.</summary>
    private const int Values = 5;

    /// <summary>The first offered type's place in XdndEnter.</summary>
    private const int FirstTypePlace = 2;

    /// <summary>The place of the action in XdndPosition.</summary>
    private const int ActionPlace = 4;

    /// <summary>The place of the time in XdndPosition.</summary>
    private const int PositionTimePlace = 3;

    /// <summary>The place of the point in XdndPosition.</summary>
    private const int PointPlace = 2;

    /// <summary>The most types XdndEnter names itself.</summary>
    private const int EnterTypes = 3;

    /// <summary>The deepest the window tree is searched.</summary>
    private const int MostDepth = 16;

    /// <summary>The pointer events a drag follows: motion and the release of a button.</summary>
    private const uint DragEvents = (1U << 3) | (1U << 6);

    /// <summary>The data being dragged, or <see langword="null"/> when no drag is under way.</summary>
    private SelectionPayload? _payload;

    /// <summary>The window under the pointer that takes drags, or 0.</summary>
    private nint _target;

    /// <summary>Whether the target said it would take the drop.</summary>
    private bool _accepted;

    /// <summary>Whether the button was let go and the data is being handed over.</summary>
    private bool _dropped;

    /// <summary>Gets a value indicating whether a drag is under way.</summary>
    public bool IsActive => _payload is not null;

    /// <summary>Gets what hands over data too large for one request, which goes on after the drag ends.</summary>
    public X11IncrementalSends Sends { get; } = new(display, window);

    /// <summary>Gets the data of a drag that has not been dropped, or <see langword="null"/>.</summary>
    internal SelectionPayload? Undropped => _dropped ? null : _payload;

    /// <summary>Starts a drag of data, which the pointer button must be down for.</summary>
    /// <param name="payload">The data.</param>
    /// <returns><see langword="true"/> when the pointer was taken for the drag.</returns>
    public bool Start(SelectionPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (IsActive)
        {
            return false;
        }

        _ = NativeMethods.XSetSelectionOwner(display, (nint)atoms.Selection, window, 0);
        if (NativeMethods.XGrabPointer(display, window, 0, DragEvents, 1, 1, 0, 0, 0) != 0)
        {
            return false;
        }

        _payload = payload;
        _target = 0;
        _accepted = false;
        _dropped = false;
        return true;
    }

    /// <summary>Follows the pointer to a place on the screen.</summary>
    /// <param name="rootX">Pixels from the left of the screen.</param>
    /// <param name="rootY">Pixels from the top of the screen.</param>
    public void Move(int rootX, int rootY)
    {
        if (!IsActive || _dropped)
        {
            return;
        }

        var found = FindTarget(rootX, rootY);
        if (found != _target)
        {
            Leave();
            _target = found;
            Enter();
        }

        if (_target == 0)
        {
            return;
        }

        Span<long> values = stackalloc long[Values];
        values.Clear();
        values[0] = window;
        values[PointPlace] = ((long)rootX << PositionShift) | (uint)(rootY & ushort.MaxValue);
        values[PositionTimePlace] = 0;
        values[ActionPlace] = atoms.CopyAction;
        Send(atoms.Position, values);
    }

    /// <summary>Lets go of the drag: drops it on a window that said it takes it, and ends it otherwise.</summary>
    public void Release()
    {
        if (!IsActive || _dropped)
        {
            return;
        }

        _ = NativeMethods.XUngrabPointer(display, 0);
        if (_target != 0 && _accepted)
        {
            Span<long> values = stackalloc long[Values];
            values.Clear();
            values[0] = window;
            Send(atoms.Drop, values);
            _dropped = true;
        }
        else
        {
            Leave();
            End();
        }

        _ = NativeMethods.XFlush(display);
    }

    /// <summary>Takes the answers of the window dragged over, and ignores any other event.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the event was an answer to this drag.</returns>
    internal bool TryHandle(ReadOnlySpan<byte> raw)
    {
        if (!IsActive || !X11EventBytes.TryReadReply(raw, out var type, out var source, out var flags) || (type != atoms.Status && type != atoms.Finished))
        {
            return false;
        }

        if (source != _target)
        {
            return true;
        }

        if (type == atoms.Status)
        {
            _accepted = (flags & 1) != 0;
            return true;
        }

        End();
        return true;
    }

    /// <summary>Answers a request for the dragged data.</summary>
    /// <param name="request">The request.</param>
    /// <returns><see langword="true"/> when the request was for the drag's selection.</returns>
    internal bool TryAnswer(in X11SelectionRequest request)
    {
        if (request.Selection != atoms.Selection)
        {
            return false;
        }

        X11Selections.Answer(display, in request, _payload, 0, Sends);
        return true;
    }

    /// <summary>Ends the drag and forgets the data.</summary>
    private void End()
    {
        _payload = null;
        _target = 0;
        _dropped = false;
    }

    /// <summary>Finds the deepest window under a point that takes drags.</summary>
    /// <param name="rootX">Pixels from the left of the screen.</param>
    /// <param name="rootY">Pixels from the top of the screen.</param>
    /// <returns>The window, or 0.</returns>
    private nint FindTarget(int rootX, int rootY)
    {
        var current = root;
        for (var depth = 0; depth < MostDepth; depth++)
        {
            // A call that fails gives no child either.
            _ = NativeMethods.XTranslateCoordinates(display, root, current, rootX, rootY, out _, out _, out var child);
            if (child == 0)
            {
                break;
            }

            current = child;
            if (X11Property.Read(display, current, (nint)atoms.Aware, 1, false, 0) is not null)
            {
                return current;
            }
        }

        return 0;
    }

    /// <summary>Tells the window under the pointer that the drag came over it.</summary>
    private void Enter()
    {
        if (_target == 0 || _payload is null)
        {
            return;
        }

        Span<long> values = stackalloc long[Values];
        values.Clear();
        values[0] = window;
        values[1] = Version << VersionShift;
        for (var i = 0; i < Math.Min(EnterTypes, _payload.Entries.Length); i++)
        {
            values[FirstTypePlace + i] = X11Selections.Atom(display, _payload.Entries[i].Type);
        }

        Send(atoms.Enter, values);
    }

    /// <summary>Tells the window under the pointer that the drag left it.</summary>
    private void Leave()
    {
        if (_target == 0)
        {
            return;
        }

        _accepted = false;
        Span<long> values = stackalloc long[Values];
        values.Clear();
        values[0] = window;
        Send(atoms.Leave, values);
    }

    /// <summary>Sends a step of the protocol to the window dragged over.</summary>
    /// <param name="type">The atom of the step.</param>
    /// <param name="values">The five values.</param>
    private void Send(long type, ReadOnlySpan<long> values)
    {
        Span<byte> message = stackalloc byte[X11EventBytes.XEventSize];
        X11EventBytes.WriteClientMessage(message, _target, type, values);
        _ = NativeMethods.XSendEvent(display, _target, 0, 0, message);
        _ = NativeMethods.XFlush(display);
    }
}
