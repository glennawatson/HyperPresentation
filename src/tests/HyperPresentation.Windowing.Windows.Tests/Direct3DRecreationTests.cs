// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Makes and drops devices over and over, as an application does when windows come and go, and makes one again after Windows removes
/// it. A process that loses something for each device stops working part way. Skips off Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DRecreationTests
{
    /// <summary>The place of RemoveDevice in the table of ID3D12Device5.</summary>
    private const int RemoveDeviceSlot = 58;

    /// <summary>How many times the device is removed in a row: more than the two kinds of adapter.</summary>
    private const int Removals = 4;

    /// <summary>More than the thousand or so process-wide thread keys a Linux graphics driver can use up, one for each load.</summary>
    private const int Direct3D11Devices = 1200;

    /// <summary>More than the thousand or so process-wide thread keys a Linux graphics driver can use up, one for each new device.</summary>
    private const int Direct3D12Devices = 1200;

    /// <summary>The side of a frame.</summary>
    private const int Side = 4;

    /// <summary>The shape of ID3D12Device5::RemoveDevice.</summary>
    /// <param name="self">The device.</param>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate void RemoveDevice(nint self);

    /// <summary>Verifies that a Direct3D 11 device can be made many times over, one at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManyDirect3D11DevicesInTurn_AllWork()
    {
        var made = 0;
        for (var i = 0; i < Direct3D11Devices; i++)
        {
            using var device = new Direct3DDevice(0);
            device.Resize(Side, Side);
            made += device.Target.IsInvalid ? 0 : 1;
        }

        await Assert.That(made).IsEqualTo(Direct3D11Devices);
    }

    /// <summary>Verifies that a Direct3D 12 device can be made many times over while another is open, as windows come and go beside the main one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManyDirect3D12DevicesInTurn_AllWork()
    {
        using var main = new Direct3D12Device(0);
        var made = 0;
        for (var i = 0; i < Direct3D12Devices; i++)
        {
            using var device = new Direct3D12Device(0);
            device.Resize(Side, Side);
            made += device.HasTarget ? 1 : 0;
        }

        await Assert.That(made).IsEqualTo(Direct3D12Devices);
    }

    /// <summary>Verifies that after Windows removes the Direct3D 12 device, a working one can be made once the old one is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovedDirect3D12Device_CanBeMadeAgain()
    {
        var working = 0;
        for (var round = 0; round < Removals; round++)
        {
            int removed;
            using (var device = new Direct3D12Device(0))
            {
                Remove(device.DevicePointer);
                removed = device.Device.RemovedReason();
            }

            if (removed == 0)
            {
                Skip.Test("This Direct3D does not remove a device when asked to.");
                return;
            }

            using var again = new Direct3D12Device(0);
            again.Resize(Side, Side);
            again.BeginFrame();
            again.EndFrame();
            working += again.Device.RemovedReason() == 0 ? 1 : 0;
        }

        await Assert.That(working).IsEqualTo(Removals);
    }

    /// <summary>Asks Direct3D to remove a device, as a driver update or a hung graphics card does.</summary>
    /// <param name="device">The ID3D12Device.</param>
    private static void Remove(nint device)
    {
        var id = new Guid("8B4F173B-2FEA-4B80-8F58-4307191AB95D");
        Marshal.ThrowExceptionForHR(Marshal.QueryInterface(device, in id, out var removable));
        try
        {
            var method = Marshal.ReadIntPtr(Marshal.ReadIntPtr(removable), RemoveDeviceSlot * IntPtr.Size);
            Marshal.GetDelegateForFunctionPointer<RemoveDevice>(method)(removable);
        }
        finally
        {
            _ = Marshal.Release(removable);
        }
    }
}
