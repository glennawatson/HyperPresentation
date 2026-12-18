// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Takes files dragged from a file manager and dropped on the window, with the drag and drop protocol (XDND) version 5.</summary>
public static class X11Drops
{
    /// <summary>The event type of a client message.</summary>
    public static readonly int ClientMessageType = 33;

    /// <summary>The event type that says a selection was converted.</summary>
    public static readonly int SelectionNotifyType = 31;

    /// <summary>The number of bits in each value of a property of atoms.</summary>
    private const int ThirtyTwoBits = 32;

    /// <summary>The version of the protocol the window speaks.</summary>
    private const int ProtocolVersion = 5;

    /// <summary>The atom type that holds atoms, for the property that says the window takes drops.</summary>
    private const nint AtomType = 4;

    /// <summary>The mode that replaces a property.</summary>
    private const int Replace = 0;

    /// <summary>How many units of a dropped list are read at most.</summary>
    private const nint MaxListUnits = 1 << 16;

    /// <summary>The shift that finds the version in the flags of an enter message.</summary>
    private const int VersionShift = 24;

    /// <summary>The flag of an enter message that says the drag offers more than three types.</summary>
    private const long MoreTypes = 1;

    /// <summary>The flag of a status or finished message that says the window takes the drop.</summary>
    private const long WillAccept = 1;

    /// <summary>Tells the programs that the window takes dropped files.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    public static void Declare(nint display, nint window, in X11DropAtoms atoms)
    {
        // Elements of format 32 are C longs.
        ReadOnlySpan<nint> version = [ProtocolVersion];
        _ = NativeMethods.XChangeProperty(display, window, (nint)atoms.Aware, AtomType, ThirtyTwoBits, Replace, MemoryMarshal.AsBytes(version), 1);
    }

    /// <summary>Takes a step of the drag and drop protocol, and ignores one that does not belong to a drop.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="offer">The drag that is over the window, which is brought up to date.</param>
    /// <param name="message">The step.</param>
    /// <param name="files">Receives the files when a drop is complete.</param>
    /// <returns><see langword="true"/> when the step belonged to a drop.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Handle(nint display, nint window, in X11DropAtoms atoms, ref X11DropOffer offer, in X11DropMessage message, out string[] files) =>
        Handle(display, window, in atoms, ref offer, in message, null, out files);

    /// <summary>Takes one step of a drop, when the data may be the window's own drag.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms.</param>
    /// <param name="offer">What the drag over the window offers.</param>
    /// <param name="message">The message.</param>
    /// <param name="own">The window's own sends, which a large drop onto the window itself needs moved along, or <see langword="null"/>.</param>
    /// <param name="files">The files dropped.</param>
    /// <returns><see langword="true"/> when the message was part of a drop.</returns>
    public static bool Handle(
        nint display,
        nint window,
        in X11DropAtoms atoms,
        ref X11DropOffer offer,
        in X11DropMessage message,
        X11IncrementalSends? own,
        out string[] files)
    {
        files = [];
        switch (message.Kind)
        {
            case X11DropMessageKind.Converted:
            {
                if (message.Selection != atoms.Selection)
                {
                    return false;
                }

                files = Receive(display, window, atoms, offer, message.Property, own);
                offer = X11DropOffer.None;
                return true;
            }

            case X11DropMessageKind.Enter:
            {
                offer = new(message.Source, OffersFiles(display, atoms, message));
                return true;
            }

            case X11DropMessageKind.Position:
            {
                Reply(display, message.Source, new(atoms.Status, window, offer.Accepts ? WillAccept : 0, offer.Accepts ? atoms.CopyAction : 0));
                return true;
            }

            case X11DropMessageKind.Leave:
            {
                offer = X11DropOffer.None;
                return true;
            }

            case X11DropMessageKind.Drop:
            {
                offer = Drop(display, window, atoms, offer, message.Time);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Tells whether a drag offers files, from the types the enter message lists and, for a long list, from the source window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="message">The enter step.</param>
    /// <returns><see langword="true"/> when the drag offers a list of addresses.</returns>
    private static bool OffersFiles(nint display, in X11DropAtoms atoms, in X11DropMessage message)
    {
        if (message.FirstType == atoms.UriList || message.SecondType == atoms.UriList || message.ThirdType == atoms.UriList)
        {
            return true;
        }

        if ((message.Flags & MoreTypes) == 0 || (message.Flags >> VersionShift) < ProtocolVersion - 1)
        {
            return false;
        }

        return X11Property.Read(display, (nint)message.Source, (nint)atoms.TypeList, MaxListUnits, false, AtomType) is { } list && list.Longs.Contains((nint)atoms.UriList);
    }

    /// <summary>Handles the drop: asks for the files when the drag offers them, and finishes the drag when it does not.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="offer">The drag over the window.</param>
    /// <param name="time">The time of the drop.</param>
    /// <returns>The drag after the drop.</returns>
    private static X11DropOffer Drop(nint display, nint window, in X11DropAtoms atoms, X11DropOffer offer, long time)
    {
        if (!offer.Accepts)
        {
            Reply(display, offer.Source, new(atoms.Finished, window, 0, 0));
            return X11DropOffer.None;
        }

        _ = NativeMethods.XConvertSelection(display, (nint)atoms.Selection, (nint)atoms.UriList, (nint)atoms.Data, window, (nint)time);
        return offer;
    }

    /// <summary>Reads the files that arrived, and tells the source the drop is done.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="offer">The drag that was asked for its files.</param>
    /// <param name="property">The property the files arrived in, or 0 when the source refused.</param>
    /// <param name="own">The window's own sends, or <see langword="null"/>.</param>
    /// <returns>The paths of the files.</returns>
    private static string[] Receive(nint display, nint window, in X11DropAtoms atoms, X11DropOffer offer, long property, X11IncrementalSends? own)
    {
        var paths = property == 0 ? [] : ReadPaths(display, window, (nint)property, own);
        var took = paths.Length > 0;
        Reply(display, offer.Source, new(atoms.Finished, window, took ? WillAccept : 0, took ? atoms.CopyAction : 0));
        return paths;
    }

    /// <summary>Reads the list of addresses in a property, and turns each into a path.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The property.</param>
    /// <param name="own">The window's own sends, or <see langword="null"/>.</param>
    /// <returns>The paths of the files in the list.</returns>
    private static string[] ReadPaths(nint display, nint window, nint property, X11IncrementalSends? own) =>
        X11IncrementalReceive.Read(display, window, property, own) is { } list ? FileUris.PathsOf(Encoding.UTF8.GetString(list)) : [];

    /// <summary>Sends a reply to the source of a drag.</summary>
    /// <param name="display">The display.</param>
    /// <param name="target">The window the reply is for, which is the source of the drag.</param>
    /// <param name="reply">What the reply says.</param>
    private static void Reply(nint display, long target, in X11DropReply reply)
    {
        Span<byte> message = stackalloc byte[X11EventBytes.XEventSize];
        X11EventBytes.WriteDropReply(message, target, in reply);
        _ = NativeMethods.XSendEvent(display, (nint)target, 0, 0, message);
        _ = NativeMethods.XFlush(display);
    }
}
