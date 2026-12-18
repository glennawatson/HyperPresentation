// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>The backends the first draw benchmarks of this project measure.</summary>
internal static class FirstDrawBackends
{
    /// <summary>Gets the backends.</summary>
    /// <returns>The backends.</returns>
    internal static IEnumerable<BakeTarget> All() => [BakeTarget.Cpu, BakeTarget.Vulkan];

    /// <summary>Makes a backend.</summary>
    /// <param name="target">Which.</param>
    /// <returns>The backend.</returns>
    /// <exception cref="InvalidOperationException">There is no Vulkan driver.</exception>
    internal static IRenderBackend Create(BakeTarget target) => target == BakeTarget.Vulkan
        ? new VulkanRenderBackend(VulkanContext.TryCreate() ?? throw new InvalidOperationException("This machine has no Vulkan driver."))
        : new CpuRenderBackend(static (_, _, _) => { });
}
