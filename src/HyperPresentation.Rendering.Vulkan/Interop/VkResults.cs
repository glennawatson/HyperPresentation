// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>Turns the VkResult of a Vulkan call into a handle or an exception.</summary>
internal static class VkResults
{
    /// <summary>Gives the handle a call made, or throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    internal static ulong Made(int result, ulong handle, string failure) =>
        result == VkConstants.Success ? handle : throw new InvalidOperationException(failure);

    /// <summary>Gives the handle a call made, or 0, Vulkan's null handle, when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <returns>The handle, or 0.</returns>
    internal static ulong MadeOrNone(int result, ulong handle) => result == VkConstants.Success ? handle : 0;

    /// <summary>Gives the handle a call made, or says the GPU is unusable when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="PlatformNotSupportedException">The call failed, so the platform layer should use another backend.</exception>
    internal static ulong MadeOrUnsupported(int result, ulong handle, string failure) =>
        result == VkConstants.Success ? handle : throw new PlatformNotSupportedException(failure);

    /// <summary>Gives the handle a call made, or frees what was made for it and throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="owned">What was made for the call, which has no other owner if the call fails.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    internal static ulong MadeOrDispose(int result, ulong handle, IDisposable owned, string failure)
    {
        if (result != VkConstants.Success)
        {
            owned.Dispose();
            throw new InvalidOperationException(failure);
        }

        return handle;
    }

    /// <summary>Throws when a call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    internal static void Check(int result, string failure)
    {
        if (result != VkConstants.Success)
        {
            throw new InvalidOperationException(failure);
        }
    }
}
