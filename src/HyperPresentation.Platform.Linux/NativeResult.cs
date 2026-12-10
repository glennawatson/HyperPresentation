// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux;

/// <summary>Checks what a system call gave back, so a failure the kernel rarely reports is handled in one tested place.</summary>
internal static class NativeResult
{
    /// <summary>Checks a file descriptor a system call made.</summary>
    /// <param name="descriptor">The descriptor, below zero when the call failed.</param>
    /// <param name="failure">What could not be made, for the exception.</param>
    /// <returns>The descriptor.</returns>
    /// <exception cref="IOException">The call failed.</exception>
    internal static int Descriptor(int descriptor, string failure) => descriptor < 0 ? throw new IOException(failure) : descriptor;
}
