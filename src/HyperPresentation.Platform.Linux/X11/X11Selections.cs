// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Answers an application that asks for a selection, the way both the clipboard and a drag hand their data over.</summary>
/// <remarks>
/// Source: the X11 Inter-Client Communication Conventions Manual (ICCCM) version 2.0, section 2. Data is put in a property of the asking window
/// in one piece, so a piece larger than the server's largest request cannot be handed over; the INCR incremental transfer is not implemented.
/// </remarks>
internal static class X11Selections
{
    /// <summary>The predefined atom of the type that lists atoms.</summary>
    private const nint AtomType = 4;

    /// <summary>The predefined atom of Latin-1 text.</summary>
    private const nint StringType = 31;

    /// <summary>The property format of atoms, which Xlib passes as C longs.</summary>
    private const int AtomFormat = 32;

    /// <summary>The most kinds a selection lists, after the list of kinds itself.</summary>
    private const int MostTypes = 8;

    /// <summary>Latin-1 that writes a question mark for what it lacks. <see cref="Encoding.Latin1"/> instead picks a look-alike letter.</summary>
    private static readonly Encoding PlainLatin1 = Encoding.GetEncoding(28_591, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);

    /// <summary>Gets the atom of a name, asking the server for it.</summary>
    /// <param name="display">The display.</param>
    /// <param name="name">The name.</param>
    /// <returns>The atom.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint Atom(nint display, string name) => NativeMethods.XInternAtom(display, Encoding.UTF8.GetBytes($"{name}\0"), 0);

    /// <summary>Puts what was asked for into the property the application named, and tells it so, or refuses.</summary>
    /// <param name="display">The display.</param>
    /// <param name="request">The request.</param>
    /// <param name="payload">What the owner of the selection offers, or <see langword="null"/> for nothing.</param>
    /// <param name="targets">The atom an application asks with to list what it can have.</param>
    /// <param name="sends">Hands over data too large for one request.</param>
    internal static void Answer(nint display, in X11SelectionRequest request, SelectionPayload? payload, nint targets, X11IncrementalSends sends)
    {
        var filled = request.Property != 0 && payload is not null && Fill(display, in request, payload, targets, sends);
        Span<byte> notify = stackalloc byte[X11EventBytes.XEventSize];
        X11EventBytes.WriteSelectionNotify(notify, in request, filled);
        _ = NativeMethods.XSendEvent(display, (nint)request.Requestor, 0, 0, notify);
        _ = NativeMethods.XFlush(display);
    }

    /// <summary>Rewrites UTF-8 text as Latin-1, which is what ICCCM says the <c>STRING</c> type holds.</summary>
    /// <param name="utf8">The text.</param>
    /// <returns>The text in Latin-1, with a question mark for each character Latin-1 lacks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte[] ToLatin1(byte[] utf8) => Encoding.Convert(Encoding.UTF8, PlainLatin1, utf8);

    /// <summary>Writes what was asked for into the property the application named.</summary>
    /// <param name="display">The display.</param>
    /// <param name="request">The request.</param>
    /// <param name="payload">The data.</param>
    /// <param name="targets">The atom of the list of kinds.</param>
    /// <param name="sends">Hands over data too large for one request.</param>
    /// <returns><see langword="true"/> when the kind is one the payload offers.</returns>
    private static bool Fill(nint display, in X11SelectionRequest request, SelectionPayload payload, nint targets, X11IncrementalSends sends)
    {
        var requestor = (nint)request.Requestor;
        var property = (nint)request.Property;
        var target = (nint)request.Target;
        if (target == targets)
        {
            var count = Math.Min(payload.Entries.Length, MostTypes);
            Span<nint> offered = stackalloc nint[MostTypes + 1];
            offered[0] = targets;
            for (var i = 0; i < count; i++)
            {
                offered[i + 1] = Atom(display, payload.Entries[i].Type);
            }

            _ = NativeMethods.XChangeProperty(display, requestor, property, AtomType, AtomFormat, 0, MemoryMarshal.AsBytes(offered[..(count + 1)]), count + 1);
            return true;
        }

        foreach (var entry in payload.Entries)
        {
            // An application that asks for the old text type takes the UTF-8 text, rewritten as the Latin-1 that type holds.
            var asOldText = target == StringType && entry.Type == "UTF8_STRING";
            if (!asOldText && target != Atom(display, entry.Type))
            {
                continue;
            }

            sends.Write(requestor, property, target, asOldText ? ToLatin1(entry.Data) : entry.Data);
            return true;
        }

        return false;
    }
}
