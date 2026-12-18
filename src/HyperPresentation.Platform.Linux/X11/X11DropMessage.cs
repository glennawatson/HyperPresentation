// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>One step of the drag and drop protocol (XDND) as the X server reports it, with the values that step carries.</summary>
/// <param name="Kind">Which step this is.</param>
/// <param name="Source">The window the drag came from. Zero for <see cref="X11DropMessageKind.Converted"/>.</param>
/// <param name="Flags">The flags of an enter step: the protocol version in the top byte, and whether the drag offers more than three types.</param>
/// <param name="FirstType">The first type an enter step lists, or 0.</param>
/// <param name="SecondType">The second type an enter step lists, or 0.</param>
/// <param name="ThirdType">The third type an enter step lists, or 0.</param>
/// <param name="X">The pointer's left position in screen pixels, for a position step.</param>
/// <param name="Y">The pointer's top position in screen pixels, for a position step.</param>
/// <param name="Time">The server time of a position or drop step.</param>
/// <param name="Selection">The selection of a converted step.</param>
/// <param name="Property">The property a converted step wrote the data into, or 0 when the source refused.</param>
[DebuggerDisplay("X11DropMessage: {Kind} from {Source}")]
public readonly record struct X11DropMessage(
    X11DropMessageKind Kind,
    long Source,
    long Flags,
    long FirstType,
    long SecondType,
    long ThirdType,
    int X,
    int Y,
    long Time,
    long Selection,
    long Property);
