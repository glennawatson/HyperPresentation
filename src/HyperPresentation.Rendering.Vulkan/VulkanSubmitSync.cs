// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The semaphores a frame's submission waits on and signals, which tie the frame to the window image it is copied into.</summary>
/// <param name="Wait">The semaphore the submission waits on before it copies into the image, or 0 for none.</param>
/// <param name="Signal">The semaphore the submission signals when it has finished, or 0 for none.</param>
[DebuggerDisplay("VulkanSubmitSync wait {Wait}, signal {Signal}")]
public readonly record struct VulkanSubmitSync(ulong Wait, ulong Signal);
