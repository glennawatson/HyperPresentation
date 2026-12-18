// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Makes the Vulkan objects one at a time with generated input and checks what each keeps.</summary>
public sealed class VulkanObjectsFuzzTests
{
    /// <summary>The reason given when there is no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of an image or target.</summary>
    private const int MostSide = 16;

    /// <summary>The most surface formats listed.</summary>
    private const int MostFormats = 4;

    /// <summary>The words of one surface format: the format and its colour space.</summary>
    private const int WordsPerFormat = 2;

    /// <summary>The bytes of one surface format.</summary>
    private const int FormatSize = 8;

    /// <summary>The bytes of the surface capabilities.</summary>
    private const int CapabilitiesSize = 52;

    /// <summary>Where the current width is in the surface capabilities.</summary>
    private const int ExtentOffset = 8;

    /// <summary>Where the optimal tiling features are in the format properties.</summary>
    private const int OptimalOffset = 4;

    /// <summary>The bytes of the format properties.</summary>
    private const int PropertiesSize = 12;

    /// <summary>The bytes of a structure written here.</summary>
    private const int StructSize = 96;

    /// <summary>The bytes of an image's memory requirements.</summary>
    private const int RequirementsSize = 24;

    /// <summary>Where the memory type bits are in the requirements.</summary>
    private const int TypeBitsOffset = 16;

    /// <summary>The largest allocation asked for.</summary>
    private const int MostBytes = 1 << 16;

    /// <summary>The usage of an image that is copied from and to.</summary>
    private const uint CopyUsage = VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination;

    /// <summary>Verifies that a submit sync and a dmabuf request read back what they were given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequestAndSync_AreReadBack()
    {
        var checkedCases = 0;
        Gen.Select(Gen.ULong, Gen.ULong, Gen.Int, Gen.Int).Sample(
            (wait, signal, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var sync = new VulkanSubmitSync(wait, signal);
                var calls = new DmabufCalls(default);
                var request = new DmabufRequest(null!, calls, width, height);
                return FieldValues.All(
                    sync.Wait == wait,
                    sync.Signal == signal,
                    request.Context is null,
                    ReferenceEquals(request.Calls, calls),
                    request.Width == width,
                    request.Height == height);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the surface format, the rebuild decision and the blit support follow the bytes the driver gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDriverAnswer_ChoosesByItsBytes()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt.Array[0, MostFormats * WordsPerFormat], Gen.Int[0, MostSide], Gen.Int[0, MostSide], Gen.UInt, Gen.Int).Sample(
            (words, width, height, features, result) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ChoosesFormat(words) && DecidesRebuild(result, width, height, (uint)words.Length) && SeesBlit(features);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a result settles only when it succeeded or the device was lost, and throws otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResult_SettlesOrThrows()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        var checkedCases = 0;
        Gen.OneOf(Gen.Const(0), Gen.Const(VkResultNames.DeviceLost), Gen.Int).Sample(
            result =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var context = VulkanContext.TryCreate()!;
                using var commands = new VulkanFrameCommands(context);
                try
                {
                    var settled = commands.Settled(result, "settle");
                    return settled ? result == 0 : result != 0 && context.IsLost;
                }
                catch (InvalidOperationException)
                {
                    return result != 0 && !VkResults.IsDeviceLost(result);
                }
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that pipelines grow their descriptor pools, remember which pool made a set once, and can be destroyed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySet_IsRememberedByItsPoolOnce()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.ULong.Sample(
            set =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pipelines = new VulkanPipelines(context);
                var count = pipelines.DescriptorPools.Count;
                var pool = pipelines.AddDescriptorPool();
                var added = FieldValues.All(pool == pipelines.DescriptorPool, pipelines.DescriptorPools.Count == count + 1, pipelines.SetLayout != 0);
                pipelines.RecordSet(set, pool);
                var taken = pipelines.TakePoolOf(set, out var from) && from == pool && !pipelines.TakePoolOf(set, out _);
                VulkanPipelineParts.Destroy(context, pipelines);
                return added && taken;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a target of any size is made with its framebuffer and command buffers keep their calls and handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTarget_HasItsSizeAndFramebuffer()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        using var pipelines = new VulkanPipelines(context);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Long).Sample(
            (width, height, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var plain = new VulkanFrameTarget(context, pipelines.RenderPass, width, height);
                using var copied = new VulkanFrameTarget(context, pipelines.RenderPass, width, height, VkEnums.ImageUsageColorAttachment | CopyUsage);
                var buffer = new VulkanCommandBuffer(context.Calls, new((nint)handle));
                return FieldValues.All(
                    plain.Width == width,
                    plain.Height == height,
                    plain.Framebuffer != 0,
                    copied.Framebuffer != 0,
                    ReferenceEquals(buffer.Calls, context.Calls),
                    buffer.Handle.Value == (nint)handle,
                    buffer.Handle.IsNull == ((nint)handle == 0));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that images and memory made through the dmabuf calls bind, and that asking for a descriptor without the function is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyImage_BindsMemoryMadeByTheDmabufCalls()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, MostBytes]).Sample(
            (width, height, bytes) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return AllocatesAndFrees(context, (ulong)bytes) && BindsImage(context, width, height) && RefusesDescriptor(context.LogicalDevice);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Checks the chosen surface format against the listed ones.</summary>
    /// <param name="words">The formats and colour spaces, in pairs.</param>
    /// <returns>Whether the choice follows the list.</returns>
    private static bool ChoosesFormat(uint[] words)
    {
        var bytes = new byte[words.Length / WordsPerFormat * FormatSize];
        for (var i = 0; i < bytes.Length / sizeof(uint); i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * sizeof(uint)), words[i]);
        }

        var chosen = VulkanSwapchain.ChooseSurfaceFormat(bytes);
        return bytes.Length == 0
            ? chosen.Format == VkEnums.FormatB8G8R8A8Unorm && chosen.ColorSpace == 0
            : chosen.Format == words[0] || chosen.Format == VkEnums.FormatB8G8R8A8Unorm;
    }

    /// <summary>Checks that a swapchain is rebuilt when out of date, or suboptimal with another size.</summary>
    /// <param name="result">The result.</param>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    /// <param name="current">The current width and height of the surface.</param>
    /// <returns>Whether the decision follows.</returns>
    private static bool DecidesRebuild(int result, int width, int height, uint current)
    {
        Span<byte> capabilities = stackalloc byte[CapabilitiesSize];
        BinaryPrimitives.WriteUInt32LittleEndian(capabilities[ExtentOffset..], current);
        BinaryPrimitives.WriteUInt32LittleEndian(capabilities[(ExtentOffset + sizeof(uint))..], current);
        var moved = current != (uint)width || current != (uint)height;
        return FieldValues.All(
            VulkanSwapchain.NeedsRebuild(VkEnums.OutOfDate, capabilities, width, height),
            VulkanSwapchain.NeedsRebuild(VkEnums.Suboptimal, capabilities, width, height) == moved,
            VulkanSwapchain.NeedsRebuild(result, capabilities, width, height) == (result == VkEnums.OutOfDate || (result == VkEnums.Suboptimal && moved)));
    }

    /// <summary>Checks that blit support is the blit destination bit of the optimal tiling features.</summary>
    /// <param name="features">The features.</param>
    /// <returns>Whether it is.</returns>
    private static bool SeesBlit(uint features)
    {
        Span<byte> properties = stackalloc byte[PropertiesSize];
        BinaryPrimitives.WriteUInt32LittleEndian(properties[OptimalOffset..], features);
        return VulkanSwapchain.SupportsBlitDestination(properties) == ((features & VkEnums.FormatFeatureBlitDestination) != 0);
    }

    /// <summary>Allocates memory of a size both ways and frees it.</summary>
    /// <param name="context">The context.</param>
    /// <param name="bytes">The size.</param>
    /// <returns>Whether both gave memory.</returns>
    private static bool AllocatesAndFrees(VulkanContext context, ulong bytes)
    {
        Span<byte> requirements = stackalloc byte[RequirementsSize];
        BinaryPrimitives.WriteUInt64LittleEndian(requirements, bytes);
        BinaryPrimitives.WriteUInt32LittleEndian(requirements[TypeBitsOffset..], uint.MaxValue);
        var plain = VulkanMemory.Allocate(context, requirements, 0);
        var chained = VulkanMemory.Allocate(context, requirements, 0, 0);
        VulkanNative.FreeMemory(context.Device, plain);
        VulkanNative.FreeMemory(context.Device, chained);
        return FieldValues.All(plain != 0, chained != 0, plain != chained);
    }

    /// <summary>Makes an image with the dmabuf calls, gives it memory and frees both.</summary>
    /// <param name="context">The context.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>Whether every step succeeded.</returns>
    private static bool BindsImage(VulkanContext context, int width, int height)
    {
        var calls = new DmabufCalls(VulkanMemoryFdFunction.Find(context));
        Span<byte> info = stackalloc byte[StructSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.ImageCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(1);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);
        create.U32((uint)width);
        create.U32((uint)height);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(0);
        create.U32(CopyUsage);
        create.U32(0);
        create.U32(0);
        create.Pointer(0);
        create.U32(VkEnums.LayoutUndefined);
        var created = calls.CreateImage(context.LogicalDevice, info, out var image);
        Span<byte> requirements = stackalloc byte[RequirementsSize];
        VulkanNative.GetImageMemoryRequirements(context.Device, image.Value, requirements);
        var memory = calls.Allocate(context, requirements, 0);
        var bound = calls.BindImageMemory(context.LogicalDevice, image, memory);
        VulkanNative.DestroyImage(context.Device, image.Value);
        VulkanNative.FreeMemory(context.Device, memory.Value);
        return FieldValues.All(created == VkConstants.Success, bound == VkConstants.Success);
    }

    /// <summary>Tells whether asking for a descriptor without the driver's function is refused.</summary>
    /// <param name="device">The device.</param>
    /// <returns>Whether both ways throw.</returns>
    private static bool RefusesDescriptor(VkDevice device)
    {
        var missing = default(VulkanMemoryFdFunction);
        return Refuses(() => _ = missing.Call(device, default, out _)) && Refuses(() => _ = new DmabufCalls(missing).GetMemoryFd(device, default, out _));
    }

    /// <summary>Tells whether an action is refused as unsupported.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether it threw.</returns>
    private static bool Refuses(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return true;
        }
    }
}
