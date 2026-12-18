// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Windowing;

/// <summary>
/// Refuses a process whose pointers are not 64 bits wide. The native structures the layers pass to Win32, DXGI, Direct3D and Vulkan
/// are laid out for 64 bit pointers, so a 32 bit process would hand the drivers misplaced fields.
/// </summary>
public static class SixtyFourBitProcess
{
    /// <summary>Throws unless the process is a 64 bit process.</summary>
    /// <exception cref="PlatformNotSupportedException">The process is a 32 bit process.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Require() => Require(Environment.Is64BitProcess);

    /// <summary>Throws unless the process is a 64 bit process.</summary>
    /// <param name="sixtyFourBit">Whether the process is a 64 bit process.</param>
    /// <exception cref="PlatformNotSupportedException"><paramref name="sixtyFourBit"/> is <see langword="false"/>.</exception>
    public static void Require(bool sixtyFourBit)
    {
        if (!sixtyFourBit)
        {
            throw new PlatformNotSupportedException("The native platform layers need a 64 bit process: their native structures are laid out for 64 bit pointers.");
        }
    }
}
