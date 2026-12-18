// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A command buffer and the device commands that record into it.</summary>
/// <param name="Calls">The commands of the device the command buffer belongs to.</param>
/// <param name="Handle">The command buffer, which <see cref="VulkanFrameCommands"/> makes.</param>
[DebuggerDisplay("VulkanCommandBuffer {Handle}")]
public readonly record struct VulkanCommandBuffer(VulkanDeviceCalls Calls, VkCommandBuffer Handle);
