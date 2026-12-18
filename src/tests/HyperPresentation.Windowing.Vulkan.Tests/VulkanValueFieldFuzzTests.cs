// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Builds the library's plain values with generated fields and reads every field back.</summary>
public sealed class VulkanValueFieldFuzzTests
{
    /// <summary>Verifies that <see cref="DmabufFrame"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanDmabufFrame_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsDmabufFrame(BuildDmabufFrame(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="GpuExtensions"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanGpuExtensions_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsGpuExtensions(BuildGpuExtensions(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="GpuSelection"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanGpuSelection_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsGpuSelection(BuildGpuSelection(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ImageTransition"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanImageTransition_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsImageTransition(BuildImageTransition(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="QuadPush"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanQuadPush_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsQuadPush(BuildQuadPush(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VulkanSwapchain.SurfaceFormat"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanSurfaceFormat_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsSurfaceFormat(BuildSurfaceFormat(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VulkanSwapchain.SwapchainSettings"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanSwapchainSettings_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsSwapchainSettings(BuildSwapchainSettings(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkBuffer"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkBuffer_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkBuffer(seed).Value == seed && new VkBuffer(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkBufferImageCopy"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkBufferImageCopy_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkBufferImageCopy(BuildVkBufferImageCopy(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkClearAttachment"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkClearAttachment_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkClearAttachment(BuildVkClearAttachment(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkClearRect"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkClearRect_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkClearRect(BuildVkClearRect(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkCommandPool"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkCommandPool_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkCommandPool(seed).Value == seed && new VkCommandPool(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkDescriptorSet"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkDescriptorSet_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkDescriptorSet(seed).Value == seed && new VkDescriptorSet(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkDeviceMemory"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkDeviceMemory_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkDeviceMemory(seed).Value == seed && new VkDeviceMemory(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkFence"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkFence_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkFence(seed).Value == seed && new VkFence(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkFramebuffer"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkFramebuffer_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkFramebuffer(seed).Value == seed && new VkFramebuffer(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkImage"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkImage_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkImage(seed).Value == seed && new VkImage(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkImageBlit"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkImageBlit_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkImageBlit(BuildVkImageBlit(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkImageCopy"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkImageCopy_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkImageCopy(BuildVkImageCopy(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkPipeline"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkPipeline_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkPipeline(seed).Value == seed && new VkPipeline(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkPipelineLayout"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkPipelineLayout_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkPipelineLayout(seed).Value == seed && new VkPipelineLayout(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkRect2D"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkRect2D_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkRect2D(BuildVkRect2D(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkRenderPass"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkRenderPass_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkRenderPass(seed).Value == seed && new VkRenderPass(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkSwapchain"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkSwapchain_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new VkSwapchain(seed).Value == seed && new VkSwapchain(seed).IsNull == (seed == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VkViewport"/> from Vulkan reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVulkanVkViewport_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVkViewport(BuildVkViewport(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Builds a DmabufFrame from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static DmabufFrame BuildDmabufFrame(FieldValues fields) => new(
        Descriptor: fields.Int(),
        Width: fields.Int(),
        Height: fields.Int(),
        Stride: fields.Int(),
        Offset: fields.Int());

    /// <summary>Builds a GpuExtensions from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static GpuExtensions BuildGpuExtensions(FieldValues fields) => new(
        Dmabuf: fields.Bool(),
        Swapchain: fields.Bool(),
        ForeignQueue: fields.Bool());

    /// <summary>Builds a GpuSelection from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static GpuSelection BuildGpuSelection(FieldValues fields) => new(
        physicalDevice: fields.Pointer(),
        name: fields.Text(),
        queueFamily: fields.UInt(),
        score: fields.Int(),
        canExportDmabuf: fields.Bool(),
        hasSwapchain: fields.Bool(),
        hasForeignQueue: fields.Bool());

    /// <summary>Builds a ImageTransition from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ImageTransition BuildImageTransition(FieldValues fields) => new(
        OldLayout: fields.UInt(),
        NewLayout: fields.UInt(),
        SourceAccess: fields.UInt(),
        DestinationAccess: fields.UInt(),
        SourceStage: fields.UInt(),
        DestinationStage: fields.UInt(),
        SourceQueueFamily: fields.UInt(),
        DestinationQueueFamily: fields.UInt());

    /// <summary>Builds a QuadPush from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static QuadPush BuildQuadPush(FieldValues fields) => new(
        X: fields.Float(),
        Y: fields.Float(),
        Width: fields.Float(),
        Height: fields.Float(),
        ViewportWidth: fields.Float(),
        ViewportHeight: fields.Float(),
        Color: BuildVulkanColor(fields));

    /// <summary>Builds a SurfaceFormat from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VulkanSwapchain.SurfaceFormat BuildSurfaceFormat(FieldValues fields) => new(
        Format: fields.UInt(),
        ColorSpace: fields.UInt());

    /// <summary>Builds a SwapchainSettings from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VulkanSwapchain.SwapchainSettings BuildSwapchainSettings(FieldValues fields) => new(
        Width: fields.UInt(),
        Height: fields.UInt(),
        ImageCount: fields.UInt(),
        Transform: fields.UInt(),
        CompositeAlpha: fields.UInt(),
        Usage: fields.UInt());

    /// <summary>Builds a VkBufferImageCopy from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkBufferImageCopy BuildVkBufferImageCopy(FieldValues fields) => new(
        BufferOffset: fields.ULong(),
        BufferRowLength: fields.UInt(),
        BufferImageHeight: fields.UInt(),
        AspectMask: fields.UInt(),
        MipLevel: fields.UInt(),
        BaseArrayLayer: fields.UInt(),
        LayerCount: fields.UInt(),
        OffsetX: fields.Int(),
        OffsetY: fields.Int(),
        OffsetZ: fields.Int(),
        Width: fields.UInt(),
        Height: fields.UInt(),
        Depth: fields.UInt());

    /// <summary>Builds a VkClearAttachment from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkClearAttachment BuildVkClearAttachment(FieldValues fields) => new(
        AspectMask: fields.UInt(),
        ColorAttachment: fields.UInt(),
        Red: fields.Float(),
        Green: fields.Float(),
        Blue: fields.Float(),
        Alpha: fields.Float());

    /// <summary>Builds a VkClearRect from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkClearRect BuildVkClearRect(FieldValues fields) => new(
        X: fields.Int(),
        Y: fields.Int(),
        Width: fields.UInt(),
        Height: fields.UInt(),
        BaseArrayLayer: fields.UInt(),
        LayerCount: fields.UInt());

    /// <summary>Builds a VkImageBlit from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkImageBlit BuildVkImageBlit(FieldValues fields) => new(
        SourceAspectMask: fields.UInt(),
        SourceMipLevel: fields.UInt(),
        SourceBaseArrayLayer: fields.UInt(),
        SourceLayerCount: fields.UInt(),
        SourceMinX: fields.Int(),
        SourceMinY: fields.Int(),
        SourceMinZ: fields.Int(),
        SourceMaxX: fields.Int(),
        SourceMaxY: fields.Int(),
        SourceMaxZ: fields.Int(),
        DestinationAspectMask: fields.UInt(),
        DestinationMipLevel: fields.UInt(),
        DestinationBaseArrayLayer: fields.UInt(),
        DestinationLayerCount: fields.UInt(),
        DestinationMinX: fields.Int(),
        DestinationMinY: fields.Int(),
        DestinationMinZ: fields.Int(),
        DestinationMaxX: fields.Int(),
        DestinationMaxY: fields.Int(),
        DestinationMaxZ: fields.Int());

    /// <summary>Builds a VkImageCopy from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkImageCopy BuildVkImageCopy(FieldValues fields) => new(
        SourceAspectMask: fields.UInt(),
        SourceMipLevel: fields.UInt(),
        SourceBaseArrayLayer: fields.UInt(),
        SourceLayerCount: fields.UInt(),
        SourceX: fields.Int(),
        SourceY: fields.Int(),
        SourceZ: fields.Int(),
        DestinationAspectMask: fields.UInt(),
        DestinationMipLevel: fields.UInt(),
        DestinationBaseArrayLayer: fields.UInt(),
        DestinationLayerCount: fields.UInt(),
        DestinationX: fields.Int(),
        DestinationY: fields.Int(),
        DestinationZ: fields.Int(),
        Width: fields.UInt(),
        Height: fields.UInt(),
        Depth: fields.UInt());

    /// <summary>Builds a VkRect2D from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkRect2D BuildVkRect2D(FieldValues fields) => new(
        X: fields.Int(),
        Y: fields.Int(),
        Width: fields.UInt(),
        Height: fields.UInt());

    /// <summary>Builds a VkViewport from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VkViewport BuildVkViewport(FieldValues fields) => new(
        X: fields.Float(),
        Y: fields.Float(),
        Width: fields.Float(),
        Height: fields.Float(),
        MinDepth: fields.Float(),
        MaxDepth: fields.Float());

    /// <summary>Builds a VulkanColor from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VulkanColor BuildVulkanColor(FieldValues fields) => new(
        Red: fields.Float(),
        Green: fields.Float(),
        Blue: fields.Float(),
        Alpha: fields.Float());

    /// <summary>Tells whether a DmabufFrame holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsDmabufFrame(in DmabufFrame value, FieldValues fields) => FieldValues.All(
        Equals(value.Descriptor, fields.Int()),
        Equals(value.Width, fields.Int()),
        Equals(value.Height, fields.Int()),
        Equals(value.Stride, fields.Int()),
        Equals(value.Offset, fields.Int()));

    /// <summary>Tells whether a GpuExtensions holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsGpuExtensions(in GpuExtensions value, FieldValues fields) => FieldValues.All(
        Equals(value.Dmabuf, fields.Bool()),
        Equals(value.Swapchain, fields.Bool()),
        Equals(value.ForeignQueue, fields.Bool()));

    /// <summary>Tells whether a GpuSelection holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsGpuSelection(in GpuSelection value, FieldValues fields) => FieldValues.All(
        Equals(value.PhysicalDevice, fields.Pointer()),
        Equals(value.Name, fields.Text()),
        Equals(value.QueueFamily, fields.UInt()),
        Equals(value.Score, fields.Int()),
        Equals(value.CanExportDmabuf, fields.Bool()),
        Equals(value.HasSwapchain, fields.Bool()),
        Equals(value.HasForeignQueue, fields.Bool()));

    /// <summary>Tells whether a ImageTransition holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsImageTransition(in ImageTransition value, FieldValues fields) => FieldValues.All(
        Equals(value.OldLayout, fields.UInt()),
        Equals(value.NewLayout, fields.UInt()),
        Equals(value.SourceAccess, fields.UInt()),
        Equals(value.DestinationAccess, fields.UInt()),
        Equals(value.SourceStage, fields.UInt()),
        Equals(value.DestinationStage, fields.UInt()),
        Equals(value.SourceQueueFamily, fields.UInt()),
        Equals(value.DestinationQueueFamily, fields.UInt()));

    /// <summary>Tells whether a QuadPush holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsQuadPush(in QuadPush value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Float()),
        Equals(value.Y, fields.Float()),
        Equals(value.Width, fields.Float()),
        Equals(value.Height, fields.Float()),
        Equals(value.ViewportWidth, fields.Float()),
        Equals(value.ViewportHeight, fields.Float()),
        Equals(value.Color, BuildVulkanColor(fields)));

    /// <summary>Tells whether a SurfaceFormat holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsSurfaceFormat(in VulkanSwapchain.SurfaceFormat value, FieldValues fields) => FieldValues.All(
        Equals(value.Format, fields.UInt()),
        Equals(value.ColorSpace, fields.UInt()));

    /// <summary>Tells whether a SwapchainSettings holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsSwapchainSettings(in VulkanSwapchain.SwapchainSettings value, FieldValues fields) => FieldValues.All(
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.ImageCount, fields.UInt()),
        Equals(value.Transform, fields.UInt()),
        Equals(value.CompositeAlpha, fields.UInt()),
        Equals(value.Usage, fields.UInt()));

    /// <summary>Tells whether a VkBufferImageCopy holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkBufferImageCopy(in VkBufferImageCopy value, FieldValues fields) => FieldValues.All(
        Equals(value.BufferOffset, fields.ULong()),
        Equals(value.BufferRowLength, fields.UInt()),
        Equals(value.BufferImageHeight, fields.UInt()),
        Equals(value.AspectMask, fields.UInt()),
        Equals(value.MipLevel, fields.UInt()),
        Equals(value.BaseArrayLayer, fields.UInt()),
        Equals(value.LayerCount, fields.UInt()),
        Equals(value.OffsetX, fields.Int()),
        Equals(value.OffsetY, fields.Int()),
        Equals(value.OffsetZ, fields.Int()),
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.Depth, fields.UInt()));

    /// <summary>Tells whether a VkClearAttachment holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkClearAttachment(in VkClearAttachment value, FieldValues fields) => FieldValues.All(
        Equals(value.AspectMask, fields.UInt()),
        Equals(value.ColorAttachment, fields.UInt()),
        Equals(value.Red, fields.Float()),
        Equals(value.Green, fields.Float()),
        Equals(value.Blue, fields.Float()),
        Equals(value.Alpha, fields.Float()));

    /// <summary>Tells whether a VkClearRect holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkClearRect(in VkClearRect value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Int()),
        Equals(value.Y, fields.Int()),
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.BaseArrayLayer, fields.UInt()),
        Equals(value.LayerCount, fields.UInt()));

    /// <summary>Tells whether a VkImageBlit holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkImageBlit(in VkImageBlit value, FieldValues fields) => FieldValues.All(
        Equals(value.SourceAspectMask, fields.UInt()),
        Equals(value.SourceMipLevel, fields.UInt()),
        Equals(value.SourceBaseArrayLayer, fields.UInt()),
        Equals(value.SourceLayerCount, fields.UInt()),
        Equals(value.SourceMinX, fields.Int()),
        Equals(value.SourceMinY, fields.Int()),
        Equals(value.SourceMinZ, fields.Int()),
        Equals(value.SourceMaxX, fields.Int()),
        Equals(value.SourceMaxY, fields.Int()),
        Equals(value.SourceMaxZ, fields.Int()),
        Equals(value.DestinationAspectMask, fields.UInt()),
        Equals(value.DestinationMipLevel, fields.UInt()),
        Equals(value.DestinationBaseArrayLayer, fields.UInt()),
        Equals(value.DestinationLayerCount, fields.UInt()),
        Equals(value.DestinationMinX, fields.Int()),
        Equals(value.DestinationMinY, fields.Int()),
        Equals(value.DestinationMinZ, fields.Int()),
        Equals(value.DestinationMaxX, fields.Int()),
        Equals(value.DestinationMaxY, fields.Int()),
        Equals(value.DestinationMaxZ, fields.Int()));

    /// <summary>Tells whether a VkImageCopy holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkImageCopy(in VkImageCopy value, FieldValues fields) => FieldValues.All(
        Equals(value.SourceAspectMask, fields.UInt()),
        Equals(value.SourceMipLevel, fields.UInt()),
        Equals(value.SourceBaseArrayLayer, fields.UInt()),
        Equals(value.SourceLayerCount, fields.UInt()),
        Equals(value.SourceX, fields.Int()),
        Equals(value.SourceY, fields.Int()),
        Equals(value.SourceZ, fields.Int()),
        Equals(value.DestinationAspectMask, fields.UInt()),
        Equals(value.DestinationMipLevel, fields.UInt()),
        Equals(value.DestinationBaseArrayLayer, fields.UInt()),
        Equals(value.DestinationLayerCount, fields.UInt()),
        Equals(value.DestinationX, fields.Int()),
        Equals(value.DestinationY, fields.Int()),
        Equals(value.DestinationZ, fields.Int()),
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.Depth, fields.UInt()));

    /// <summary>Tells whether a VkRect2D holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkRect2D(in VkRect2D value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Int()),
        Equals(value.Y, fields.Int()),
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()));

    /// <summary>Tells whether a VkViewport holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVkViewport(in VkViewport value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Float()),
        Equals(value.Y, fields.Float()),
        Equals(value.Width, fields.Float()),
        Equals(value.Height, fields.Float()),
        Equals(value.MinDepth, fields.Float()),
        Equals(value.MaxDepth, fields.Float()));
}
