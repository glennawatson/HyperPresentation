// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The window system a Vulkan context makes surfaces for, which the platform opening the window knows.</summary>
public enum VulkanSurfaceKind
{
    /// <summary>No surface: the context draws off screen, or hands frames on as dmabufs.</summary>
    None = 0,

    /// <summary>X11 windows, through <c>VK_KHR_xlib_surface</c>.</summary>
    Xlib = 1,

    /// <summary>Win32 windows, through <c>VK_KHR_win32_surface</c>.</summary>
    Win32 = 2,
}
