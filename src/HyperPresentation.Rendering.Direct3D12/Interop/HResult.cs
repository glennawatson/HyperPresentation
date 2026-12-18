// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>Turns a failed HRESULT into an exception.</summary>
public static class HResult
{
    /// <summary>DXGI_ERROR_DEVICE_HUNG: the GPU stopped answering.</summary>
    private const int DeviceHung = unchecked((int)0x887A0006);

    /// <summary>DXGI_ERROR_DEVICE_REMOVED: the GPU was removed or its driver was updated.</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>DXGI_ERROR_DEVICE_RESET: the GPU was reset because of a bad command.</summary>
    private const int DeviceReset = unchecked((int)0x887A0007);

    /// <summary>DXGI_ERROR_DRIVER_INTERNAL_ERROR: the driver failed and the device must be made again.</summary>
    private const int DriverInternalError = unchecked((int)0x887A0020);

    /// <summary>Tells whether an HRESULT from presenting means the device is gone for good, so every later call on it fails.</summary>
    /// <param name="result">The HRESULT.</param>
    /// <returns><see langword="true"/> for a hung, removed or reset device or a driver failure.</returns>
    public static bool IsDeviceLost(int result) => result is DeviceHung or DeviceRemoved or DeviceReset or DriverInternalError;

    /// <summary>Throws when an HRESULT reports a failure.</summary>
    /// <param name="result">The HRESULT.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Check(int result, string action) => Check(result, action, string.Empty);

    /// <summary>Throws when an HRESULT reports a failure, adding the text the failing call gave.</summary>
    /// <param name="result">The HRESULT.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <param name="detail">What the call said about the failure, or an empty string.</param>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static void Check(int result, string action, string detail)
    {
        if (result >= 0)
        {
            return;
        }

        var message = $"Direct3D 12 could not {action} (HRESULT 0x{result:X8}).";
        throw new InvalidOperationException(detail.Length == 0 ? message : $"{message} {detail}");
    }
}
