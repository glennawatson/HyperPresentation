// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12.Interop;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>
/// Keeps one device of each kind of adapter alive for the life of the process. Direct3D 12 hands the same device to everyone who asks
/// for one on an adapter, so holding it means later devices cost nothing new. Without this, some Linux drivers under Wine lose a
/// process-wide resource for each device until the process dies. A removed device is let go before the next one is asked for,
/// because Direct3D 12 refuses to make a new device while anything still holds the removed one.
/// </summary>
/// <remarks>Internal: state the library owns for the whole process, which no caller may release.</remarks>
internal static class Direct3D12KeptDevices
{
    /// <summary>Guards the held devices, as windows may be made on more than one thread.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The device held for the graphics card.</summary>
    private static Direct3DInterface<ID3D12Device>? _hardware;

    /// <summary>The device held for the software rasteriser.</summary>
    private static Direct3DInterface<ID3D12Device>? _software;

    /// <summary>Lets go of a held device that Windows reports as removed.</summary>
    /// <param name="software">Whether the device is the software rasteriser's.</param>
    internal static void DropRemoved(bool software)
    {
        lock (Gate)
        {
            ref var held = ref Slot(software);
            if (held is null || held.Value.RemovedReason() == 0)
            {
                return;
            }

            held.Dispose();
            held = null;
        }
    }

    /// <summary>Holds a device that has been shown to work, unless one is already held.</summary>
    /// <param name="software">Whether the device is the software rasteriser's.</param>
    /// <param name="device">The ID3D12Device; a reference of its own is taken.</param>
    internal static void Keep(bool software, nint device)
    {
        lock (Gate)
        {
            ref var held = ref Slot(software);
            if (held is not null)
            {
                return;
            }

            _ = Marshal.AddRef(device);
            held = new(new(device, ownsHandle: true));
        }
    }

    /// <summary>Gets where the device of a kind of adapter is held.</summary>
    /// <param name="software">Whether it is the software rasteriser's.</param>
    /// <returns>The field.</returns>
    private static ref Direct3DInterface<ID3D12Device>? Slot(bool software) => ref software ? ref _software : ref _hardware;
}
