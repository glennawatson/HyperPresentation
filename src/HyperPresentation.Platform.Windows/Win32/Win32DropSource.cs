// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Ends a drag of files when the button is let go, and cancels it when Escape is pressed.</summary>
/// <remarks>Internal: it is the COM object handed to <c>DoDragDrop</c>, which only <see cref="Win32FileDrag"/> makes.</remarks>
[GeneratedComClass]
[SupportedOSPlatform("windows")]
internal sealed partial class Win32DropSource : IWin32DropSource
{
    /// <summary>The result that ends the drag with a drop.</summary>
    internal const int Drop = 0x00040100;

    /// <summary>The result that cancels the drag.</summary>
    internal const int Cancel = 0x00040101;

    /// <summary>The result that asks for the system's drag pointers.</summary>
    private const int DefaultCursors = 0x00040102;

    /// <summary>The key state bit of the left mouse button.</summary>
    private const uint LeftButton = 1;

    /// <inheritdoc/>
    public int QueryContinueDrag(int escapePressed, uint keyState)
    {
        if (escapePressed != 0)
        {
            return Cancel;
        }

        return (keyState & LeftButton) != 0 ? 0 : Drop;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GiveFeedback(uint effect) => DefaultCursors;
}
