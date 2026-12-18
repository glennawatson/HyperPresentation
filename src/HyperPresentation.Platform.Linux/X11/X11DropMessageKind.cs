// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The steps of the drag and drop protocol (XDND) a window is told about.</summary>
public enum X11DropMessageKind
{
    /// <summary>A drag came over the window (XdndEnter).</summary>
    Enter = 0,

    /// <summary>The drag moved over the window (XdndPosition).</summary>
    Position = 1,

    /// <summary>The drag left the window (XdndLeave).</summary>
    Leave = 2,

    /// <summary>The drag was let go over the window (XdndDrop).</summary>
    Drop = 3,

    /// <summary>The server converted the dragged data and put it in a property (SelectionNotify).</summary>
    Converted = 4,
}
