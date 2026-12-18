// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Testing;

/// <summary>
/// The C library's own copy of the process environment. On Linux, <see cref="Environment.SetEnvironmentVariable(string, string?)"/> changes only the
/// copy .NET keeps, and libX11 reads DISPLAY from the C library's copy, so a test that picks the X server must change both.
/// </summary>
internal static partial class LibCEnvironment
{
    /// <summary>The C library.</summary>
    private const string LibC = "libc.so.6";

    /// <summary>Native <c>setenv</c>.</summary>
    /// <param name="name">The variable name.</param>
    /// <param name="value">The value.</param>
    /// <param name="overwrite">Nonzero to replace an existing value.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(LibC, EntryPoint = "setenv", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int SetEnvironment(string name, string value, int overwrite);

    /// <summary>Native <c>unsetenv</c>.</summary>
    /// <param name="name">The variable name.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(LibC, EntryPoint = "unsetenv", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int UnsetEnvironment(string name);

    /// <summary>Gives a variable the same value in the C library's copy of the environment as .NET holds.</summary>
    /// <param name="name">The variable name.</param>
    /// <param name="value">The value, or <see langword="null"/> to remove the variable.</param>
    internal static void Mirror(string name, string? value)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        _ = value is null ? UnsetEnvironment(name) : SetEnvironment(name, value, 1);
    }

    /// <summary>Reads a variable from the C library's copy of the environment, which is the one native libraries such as libX11 read.</summary>
    /// <param name="name">The variable name.</param>
    /// <returns>The value, or <see langword="null"/> when the variable is not set or the system has no such library.</returns>
    internal static string? Read(string name) => OperatingSystem.IsLinux() ? Marshal.PtrToStringUTF8(GetEnvironmentPointer(name)) : null;

    /// <summary>Native <c>getenv</c>.</summary>
    /// <param name="name">The variable name.</param>
    /// <returns>A pointer to the value the C library holds, or zero when the variable is not set.</returns>
    [LibraryImport(LibC, EntryPoint = "getenv", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial nint GetEnvironmentPointer(string name);
}
