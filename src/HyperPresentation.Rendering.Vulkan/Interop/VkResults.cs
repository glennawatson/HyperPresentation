// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>Turns the VkResult of a Vulkan call into a handle or an exception. Every exception names the VkResult.</summary>
public static class VkResults
{
    /// <summary>Gives the handle a call made, or throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static ulong Made(int result, ulong handle, string failure) =>
        result == VkConstants.Success ? handle : throw Failed(result, failure);

    /// <summary>Gives the dispatchable handle a call made, or throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static nint Made(int result, nint handle, string failure) =>
        result == VkConstants.Success ? handle : throw Failed(result, failure);

    /// <summary>Gives the handle a call made, or 0, Vulkan's null handle, when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <returns>The handle, or 0.</returns>
    public static ulong MadeOrNone(int result, ulong handle) => result == VkConstants.Success ? handle : 0;

    /// <summary>Gives the dispatchable handle a call made, or 0, Vulkan's null handle, when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <returns>The handle, or 0.</returns>
    public static nint MadeOrNone(int result, nint handle) => result == VkConstants.Success ? handle : 0;

    /// <summary>Gives the dispatchable handle a call made, or says the GPU is unusable when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="PlatformNotSupportedException">The call failed, so the platform layer should use another backend.</exception>
    public static nint MadeOrUnsupported(int result, nint handle, string failure) =>
        result == VkConstants.Success ? handle : throw new PlatformNotSupportedException(Describe(failure, result));

    /// <summary>Gives the handle a call made, or frees what was made for it and throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="handle">The handle the call wrote.</param>
    /// <param name="owned">What was made for the call, which has no other owner if the call fails.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static ulong MadeOrDispose(int result, ulong handle, IDisposable owned, string failure)
    {
        if (result != VkConstants.Success)
        {
            owned.Dispose();
            throw Failed(result, failure);
        }

        return handle;
    }

    /// <summary>Frees what was made for a call and throws when the call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="owned">What was made for the call, which has no other owner if the call fails.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static void CheckOrDispose(int result, IDisposable owned, string failure)
    {
        if (result == VkConstants.Success)
        {
            return;
        }

        owned.Dispose();
        throw Failed(result, failure);
    }

    /// <summary>Throws when a call failed.</summary>
    /// <param name="result">The VkResult the call returned.</param>
    /// <param name="failure">What the exception says when the call failed.</param>
    /// <exception cref="InvalidOperationException">The call failed.</exception>
    public static void Check(int result, string failure)
    {
        if (result != VkConstants.Success)
        {
            throw Failed(result, failure);
        }
    }

    /// <summary>Tells whether a result means the device is gone for good, so every later call on it fails.</summary>
    /// <param name="result">The VkResult.</param>
    /// <returns><see langword="true"/> for VK_ERROR_DEVICE_LOST.</returns>
    public static bool IsDeviceLost(int result) => result == VkResultNames.DeviceLost;

    /// <summary>Says what failed and which VkResult the driver gave.</summary>
    /// <param name="failure">What failed.</param>
    /// <param name="result">The VkResult.</param>
    /// <returns>The text.</returns>
    public static string Describe(string failure, int result) => $"{failure} ({VkResultNames.Describe(result)})";

    /// <summary>Gives the first of two results that failed, or success.</summary>
    /// <param name="first">The first result.</param>
    /// <param name="second">The second result.</param>
    /// <returns>The first result when it failed; otherwise, the second.</returns>
    /// <remarks>Internal so the tests can reach FirstFailure without a driver that fails.</remarks>
    internal static int FirstFailure(int first, int second) => first == VkConstants.Success ? second : first;

    /// <summary>Waits for submitted work when the driver took it.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="taken">The result of submitting.</param>
    /// <param name="state">What the wait needs.</param>
    /// <param name="wait">Waits for the work.</param>
    /// <returns>The result of waiting, or of submitting when that failed.</returns>
    /// <remarks>Internal so the tests can reach WaitWhenTaken without a driver that fails.</remarks>
    internal static int WaitWhenTaken<TState>(int taken, TState state, Func<TState, int> wait) =>
        taken == VkConstants.Success ? wait(state) : taken;

    /// <summary>Makes the exception for a failed call.</summary>
    /// <param name="result">The VkResult.</param>
    /// <param name="failure">What failed.</param>
    /// <returns>The exception.</returns>
    private static InvalidOperationException Failed(int result, string failure) => new(Describe(failure, result));
}
