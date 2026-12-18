// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>Names the VkResult values a call can give, so a failure can say what happened. Internal: native constants, which as public consts would be copied into callers.</summary>
internal static class VkResultNames
{
    /// <summary>The VkResult named VK_NOT_READY.</summary>
    internal const int NotReady = 1;

    /// <summary>The VkResult named VK_TIMEOUT.</summary>
    internal const int Timeout = 2;

    /// <summary>The VkResult named VK_INCOMPLETE.</summary>
    internal const int Incomplete = 5;

    /// <summary>The VkResult named VK_ERROR_OUT_OF_HOST_MEMORY.</summary>
    internal const int OutOfHostMemory = -1;

    /// <summary>The VkResult named VK_ERROR_OUT_OF_DEVICE_MEMORY.</summary>
    internal const int OutOfDeviceMemory = -2;

    /// <summary>The VkResult named VK_ERROR_INITIALIZATION_FAILED.</summary>
    internal const int InitializationFailed = -3;

    /// <summary>VK_ERROR_DEVICE_LOST, which means the GPU was reset or removed and every later call on the device fails.</summary>
    internal const int DeviceLost = -4;

    /// <summary>The VkResult named VK_ERROR_MEMORY_MAP_FAILED.</summary>
    internal const int MemoryMapFailed = -5;

    /// <summary>The VkResult named VK_ERROR_EXTENSION_NOT_PRESENT.</summary>
    internal const int ExtensionNotPresent = -7;

    /// <summary>The VkResult named VK_ERROR_FEATURE_NOT_PRESENT.</summary>
    internal const int FeatureNotPresent = -8;

    /// <summary>The VkResult named VK_ERROR_INCOMPATIBLE_DRIVER.</summary>
    internal const int IncompatibleDriver = -9;

    /// <summary>The VkResult named VK_ERROR_TOO_MANY_OBJECTS.</summary>
    internal const int TooManyObjects = -10;

    /// <summary>The VkResult named VK_ERROR_FORMAT_NOT_SUPPORTED.</summary>
    internal const int FormatNotSupported = -11;

    /// <summary>The VkResult named VK_ERROR_FRAGMENTED_POOL.</summary>
    internal const int FragmentedPool = -12;

    /// <summary>The VkResult named VK_ERROR_OUT_OF_POOL_MEMORY.</summary>
    internal const int OutOfPoolMemory = -1_000_069_000;

    /// <summary>The VkResult named VK_ERROR_SURFACE_LOST_KHR.</summary>
    internal const int SurfaceLost = -1_000_000_000;

    /// <summary>The VkResult named VK_ERROR_NATIVE_WINDOW_IN_USE_KHR.</summary>
    internal const int NativeWindowInUse = -1_000_000_001;

    /// <summary>Gives the name of a VkResult and its number, such as <c>VK_ERROR_DEVICE_LOST (-4)</c>.</summary>
    /// <param name="result">The VkResult.</param>
    /// <returns>The text; a result with no name here shows as <c>VkResult</c> and its number.</returns>
    internal static string Describe(int result) => result switch
    {
        VkConstants.Success => $"VK_SUCCESS ({result})",
        NotReady => $"VK_NOT_READY ({result})",
        Timeout => $"VK_TIMEOUT ({result})",
        Incomplete => $"VK_INCOMPLETE ({result})",
        OutOfHostMemory => $"VK_ERROR_OUT_OF_HOST_MEMORY ({result})",
        OutOfDeviceMemory => $"VK_ERROR_OUT_OF_DEVICE_MEMORY ({result})",
        InitializationFailed => $"VK_ERROR_INITIALIZATION_FAILED ({result})",
        DeviceLost => $"VK_ERROR_DEVICE_LOST ({result})",
        MemoryMapFailed => $"VK_ERROR_MEMORY_MAP_FAILED ({result})",
        ExtensionNotPresent => $"VK_ERROR_EXTENSION_NOT_PRESENT ({result})",
        FeatureNotPresent => $"VK_ERROR_FEATURE_NOT_PRESENT ({result})",
        IncompatibleDriver => $"VK_ERROR_INCOMPATIBLE_DRIVER ({result})",
        TooManyObjects => $"VK_ERROR_TOO_MANY_OBJECTS ({result})",
        FormatNotSupported => $"VK_ERROR_FORMAT_NOT_SUPPORTED ({result})",
        FragmentedPool => $"VK_ERROR_FRAGMENTED_POOL ({result})",
        OutOfPoolMemory => $"VK_ERROR_OUT_OF_POOL_MEMORY ({result})",
        SurfaceLost => $"VK_ERROR_SURFACE_LOST_KHR ({result})",
        NativeWindowInUse => $"VK_ERROR_NATIVE_WINDOW_IN_USE_KHR ({result})",
        VkEnums.Suboptimal => $"VK_SUBOPTIMAL_KHR ({result})",
        VkEnums.OutOfDate => $"VK_ERROR_OUT_OF_DATE_KHR ({result})",
        _ => $"VkResult {result}",
    };
}
