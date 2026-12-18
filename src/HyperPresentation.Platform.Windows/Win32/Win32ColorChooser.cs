// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Shows the system's colour chooser, open on its full form with the custom colours beside the basic ones.</summary>
[SupportedOSPlatform("windows")]
public static class Win32ColorChooser
{
    /// <summary>Starts on the colour given, and opens the custom colour part at once.</summary>
    private const uint StartOpen = 0x01 | 0x02;

    /// <summary>The custom colours the chooser keeps.</summary>
    private const int CustomColors = 16;

    /// <summary>The bits of a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>An opaque alpha.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>Shows the chooser and waits for the user's choice.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as opaque ARGB, or null on cancellation.</returns>
    public static uint? Choose(nint owner, uint initial)
    {
        // The chooser keeps the address of its custom colours while it is open, so the array is pinned for the call.
        var custom = GCHandle.Alloc(new uint[CustomColors], GCHandleType.Pinned);
        try
        {
            var choice = new ColorChoice(owner, Swap(initial & ColorBits), custom.AddrOfPinnedObject(), StartOpen);
            return NativeMethods.ChooseColor(ref choice) != 0 ? Opaque | Swap(choice.Result & ColorBits) : null;
        }
        finally
        {
            custom.Free();
        }
    }

    /// <summary>Swaps red and blue, between ARGB's 0x00RRGGBB and Windows' 0x00BBGGRR.</summary>
    /// <param name="color">The colour.</param>
    /// <returns>The colour with red and blue swapped.</returns>
    private static uint Swap(uint color) => ((color & 0xFF) << 16) | (color & 0xFF00) | ((color >> 16) & 0xFF);
}
