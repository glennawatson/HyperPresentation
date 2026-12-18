// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Windows;

/// <summary>The native calls that read a person's preferences.</summary>
internal static partial class NativeMethods
{
    /// <summary>The HKEY_CURRENT_USER key.</summary>
    private const int CurrentUser = unchecked((int)0x80000001);

    /// <summary>The RRF_RT_REG_DWORD restriction of <c>RegGetValueW</c>.</summary>
    private const uint OnlyNumbers = 0x10;

    /// <summary>Native <c>SystemParametersInfoW</c> for a setting that fills a structure.</summary>
    /// <param name="action">The setting.</param>
    /// <param name="parameter">The structure's size.</param>
    /// <param name="value">The first word of the structure.</param>
    /// <param name="flags">0 when only reading.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SystemParametersInfoW")]
    internal static partial int SystemParametersInfo(uint action, uint parameter, ref uint value, uint flags);

    /// <summary>Native <c>GetUserDefaultLocaleName</c>.</summary>
    /// <param name="name">The first character of the buffer.</param>
    /// <param name="length">The characters the buffer holds.</param>
    /// <returns>The characters written, with the ending zero, or 0 on failure.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetUserDefaultLocaleName")]
    internal static partial int GetUserDefaultLocaleName(ref ushort name, int length);

    /// <summary>Native <c>GetSystemPowerStatus</c>.</summary>
    /// <param name="status">The first byte of a SYSTEM_POWER_STATUS structure.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetSystemPowerStatus")]
    internal static partial int GetSystemPowerStatus(ref byte status);

    /// <summary>Reads a DWORD of the current user's registry.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value's name.</param>
    /// <param name="number">Receives the number.</param>
    /// <param name="size">The bytes of the number.</param>
    /// <returns>0 on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ReadCurrentUserNumber(string key, string value, out uint number, ref uint size) =>
        RegGetValue(CurrentUser, key, value, OnlyNumbers, 0, out number, ref size);

    /// <summary>Native <c>RegGetValueW</c>.</summary>
    /// <param name="root">The open key.</param>
    /// <param name="key">The key under it.</param>
    /// <param name="value">The value's name.</param>
    /// <param name="flags">The types allowed.</param>
    /// <param name="type">Receives the type, or 0.</param>
    /// <param name="data">Receives the number.</param>
    /// <param name="size">The bytes of the number.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport("advapi32.dll", EntryPoint = "RegGetValueW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegGetValue(nint root, string key, string value, uint flags, nint type, out uint data, ref uint size);
}
