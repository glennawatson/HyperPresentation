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
