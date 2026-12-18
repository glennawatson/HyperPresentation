// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Vulkan handle types: each keeps its value, and only 0 is the null handle.</summary>
public sealed class VkHandlesTests
{
    /// <summary>A handle value the examples use.</summary>
    private const ulong Value = 0x0123_4567_89AB_CDEF;

    /// <summary>A pointer-sized handle value the examples use.</summary>
    private const nint Address = 0x0123_4567;

    /// <summary>Verifies the default of every handle type is the null handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_IsTheNullHandle()
    {
        await Assert.That(default(VkDevice).IsNull).IsTrue();
        await Assert.That(default(VkQueue).IsNull).IsTrue();
        await Assert.That(default(VkCommandBuffer).IsNull).IsTrue();
        await Assert.That(default(VkBuffer).IsNull).IsTrue();
        await Assert.That(default(VkImage).IsNull).IsTrue();
        await Assert.That(default(VkDeviceMemory).IsNull).IsTrue();
        await Assert.That(default(VkRenderPass).IsNull).IsTrue();
        await Assert.That(default(VkFramebuffer).IsNull).IsTrue();
        await Assert.That(default(VkPipeline).IsNull).IsTrue();
        await Assert.That(default(VkPipelineLayout).IsNull).IsTrue();
        await Assert.That(default(VkDescriptorSet).IsNull).IsTrue();
        await Assert.That(default(VkCommandPool).IsNull).IsTrue();
        await Assert.That(default(VkFence).IsNull).IsTrue();
        await Assert.That(default(VkSemaphore).IsNull).IsTrue();
        await Assert.That(default(VkSwapchain).IsNull).IsTrue();
    }

    /// <summary>Verifies a handle keeps the value it was made with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handle_KeepsItsValue()
    {
        await Assert.That(new VkImage(Value).Value).IsEqualTo(Value);
        await Assert.That(new VkFence(Value).Value).IsEqualTo(Value);
        await Assert.That(new VkDevice(Address).Value).IsEqualTo(Address);
        await Assert.That(new VkCommandBuffer(Address).Value).IsEqualTo(Address);
        await Assert.That(new VkQueue(Address).IsNull).IsFalse();
    }

    /// <summary>Verifies two handles are equal exactly when their values are, and are null exactly when the value is 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_CompareAsTheirValuesDo()
    {
        var checkedCases = 0;
        Gen.Select(Gen.ULong, Gen.ULong).Sample(
            (left, right) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return (new VkImage(left) == new VkImage(right)) == (left == right)
                    && new VkBuffer(left).IsNull == (left == 0)
                    && new VkSemaphore(right).Value == right
                    && new VkImage(left).GetHashCode() == new VkImage(left).GetHashCode();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies two pointer-sized handles are equal exactly when their values are, and are null exactly when the value is 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddresses_CompareAsTheirValuesDo()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Long, Gen.Long).Sample(
            (left, right) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return (new VkDevice((nint)left) == new VkDevice((nint)right)) == ((nint)left == (nint)right)
                    && new VkQueue((nint)left).IsNull == ((nint)left == 0)
                    && new VkCommandBuffer((nint)right).Value == (nint)right;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
