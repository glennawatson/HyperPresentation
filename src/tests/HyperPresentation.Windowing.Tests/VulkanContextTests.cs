// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using VulkanNativeMethods = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a Vulkan device can be created. The test skips on machines with no Vulkan driver.</summary>
public sealed class VulkanContextTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>A context is created on a real driver, names its GPU and shuts down cleanly.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ContextCreatesADeviceAndDisposes()
    {
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        await Assert.That(context.DeviceName).IsNotEmpty();
    }

    /// <summary>The driver accepts the render pass, layouts, samplers and both pipelines.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DriverAcceptsThePipelines()
    {
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var pipelines = new VulkanPipelines(context);

        await Assert.That(pipelines.TilePipeline).IsNotEqualTo(0UL);
        await Assert.That(pipelines.SolidPipeline).IsNotEqualTo(0UL);
    }

    /// <summary>A GPU that does not list the sharing extensions, or has no function to export memory, shares no images.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GpuWithoutTheSharingFunction_SharesNothing()
    {
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        await Assert.That(VulkanDmabufChain.SharesWhenOffered(context, offered: false)).IsFalse();
        await Assert.That(VulkanDmabufChain.SharesThrough(context, 0)).IsFalse();
    }

    /// <summary>A function the loader does not export fails as a missing import would, and so does a missing loader.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Require_FailsAsAMissingImportWould()
    {
        const nint address = 1;

        await Assert.That(static () => VulkanNativeMethods.Require(0, 0)).Throws<DllNotFoundException>();
        await Assert.That(static () => VulkanNativeMethods.Require(0, address)).Throws<EntryPointNotFoundException>();
        await Assert.That(VulkanNativeMethods.Require(address, 0)).IsEqualTo(address);
    }
}
