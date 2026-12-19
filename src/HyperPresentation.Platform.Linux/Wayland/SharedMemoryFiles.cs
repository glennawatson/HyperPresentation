// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Makes the memory a window shares with the compositor.</summary>
internal static class SharedMemoryFiles
{
    /// <summary>Makes the memory file behind a pool. It is closed in programs this one starts, which have no use for its frames.</summary>
    /// <returns>The descriptor, which the caller closes.</returns>
    /// <exception cref="IOException">The system could not create the shared memory file.</exception>
    /// <remarks>Internal: only a pool makes these files.</remarks>
    internal static int CreateMemoryFile()
    {
        const uint closeOnExec = 1;
        return NativeResult.Descriptor(NativeMethods.MemfdCreate("hyperpresentation-frame", closeOnExec), "The system could not create a shared memory file.");
    }
}
