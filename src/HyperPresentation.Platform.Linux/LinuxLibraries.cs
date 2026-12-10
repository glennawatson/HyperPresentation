// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Platform;

namespace HyperPresentation.Platform.Linux;

/// <summary>The native libraries this assembly imports and the file names each is installed under.</summary>
internal static class LinuxLibraries
{
    /// <summary>
    /// The file names of each library, by the name the imports use. Only libX11's development package installs the name without
    /// a version. The table never changes.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string[]> Files = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [X11.NativeMethods.Library] = ["libX11.so.6", "libX11.so"],
        [Wayland.NativeMethods.Library] = ["libc.so.6"],
    };

    /// <summary>Tells the loader which files hold the libraries. Safe to call more than once.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Register() => _ = NativeLibraries.Register(typeof(LinuxLibraries).Assembly, Files);
}
