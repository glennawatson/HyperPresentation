// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkClearAttachment</c>, a colour attachment to clear, with the colour to clear it to. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="AspectMask">The image aspects to clear, 1 for colour.</param>
/// <param name="ColorAttachment">The index of the colour attachment.</param>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
/// <param name="Alpha">The alpha channel.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkClearAttachment")]
public readonly record struct VkClearAttachment(
    uint AspectMask,
    uint ColorAttachment,
    float Red,
    float Green,
    float Blue,
    float Alpha);
