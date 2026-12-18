// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>Tells whether a failed command buffer means its GPU is gone, so that nothing more can be drawn with the device.</summary>
public static class MetalDeviceLoss
{
    /// <summary><c>MTLCommandBufferErrorAccessRevoked</c>: the system stopped letting the process use the GPU.</summary>
    private const nint AccessRevoked = 4;

    /// <summary><c>MTLCommandBufferErrorDeviceRemoved</c>: the GPU was unplugged or removed.</summary>
    private const nint DeviceRemoved = 11;

    /// <summary>Gets whether a command buffer's error code means the device is lost. Other errors fail one frame only.</summary>
    /// <param name="errorCode">The code of the command buffer's <c>NSError</c>.</param>
    /// <returns><see langword="true"/> when the device is lost.</returns>
    public static bool Means(nint errorCode) => errorCode is AccessRevoked or DeviceRemoved;
}
