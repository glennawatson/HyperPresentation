// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Numerics;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Vulkan values and the decisions made from what a driver reports, over any input. None of these need a GPU.</summary>
public sealed class VulkanValuesFuzzTests
{
    /// <summary>The bytes of a VkSurfaceCapabilitiesKHR.</summary>
    private const int CapabilitiesBytes = 52;

    /// <summary>Where the current width of a surface is.</summary>
    private const int CurrentWidthOffset = 8;

    /// <summary>Where the supported usage of a surface is.</summary>
    private const int UsageOffset = 48;

    /// <summary>The most semaphores of a swapchain.</summary>
    private const int MostImages = 8;

    /// <summary>The largest side of a surface.</summary>
    private const int MostSide = 10_000;

    /// <summary>The largest channel of a colour.</summary>
    private const float MostChannel = 255;

    /// <summary>The most two floats that are the same value may differ by.</summary>
    private const float Tolerance = 0.0001F;

    /// <summary>The shift of the alpha channel.</summary>
    private const int AlphaShift = 24;

    /// <summary>Verifies that a colour is premultiplied, so no channel is above its alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColor_IsPremultiplied()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            argb =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var color = VulkanColor.FromArgb(argb);
                return Math.Abs(color.Alpha - ((argb >> AlphaShift) / MostChannel)) < Tolerance && color.Red <= color.Alpha && color.Green <= color.Alpha
                    && color.Blue <= color.Alpha && color.Blue >= 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that operations are equal exactly when every part is, and that equal ones hash alike.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDrawOps_AreEqualOnlyWhenEveryPartIs()
    {
        var checkedCases = 0;
        var small = Gen.Int[0, 1];
        var op = Gen.Select(small, small, small, Gen.Bool, static (kind, place, shade, smooth) =>
            new VulkanDrawOp((VulkanDrawKind)kind, null, place, place, place, place, new VulkanColor(shade, shade, shade, shade), smooth));
        Gen.Select(op, op).Sample(
            (left, right) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var same = left.Kind == right.Kind && left.Smooth == right.Smooth && Math.Abs(left.X - right.X) < Tolerance && left.Color == right.Color;
                return left.Equals(right) == same && (left == right) == same && (!same || left.GetHashCode() == right.GetHashCode());
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the plain records give back what they were made of, and a transition without queues moves none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_AreKept()
    {
        var checkedCases = 0;
        Gen.Select(Gen.UInt, Gen.UInt, Gen.Int, Gen.Bool).Sample(
            (first, second, number, flag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var moved = new ImageTransition(first, second, first, second, first, second);
                var extensions = new GpuExtensions(flag, !flag, flag);
                var request = new DmabufRequest(null!, null!, number, number);
                var blit = new BlitSize(number, number, number, number);
                var push = new QuadPush(first, second, first, second, first, second, default);
                var sync = new VulkanSubmitSync(first, second);
                var format = new SurfaceFormat(first, second);
                var settings = new SwapchainSettings(first, second, first, second, first, second);
                var retired = new VulkanRetired(null!, first, second);
                return moved.SourceQueueFamily == VkEnums.QueueFamilyIgnored && moved.DestinationQueueFamily == VkEnums.QueueFamilyIgnored
                    && moved with { OldLayout = second } == moved with { OldLayout = second } && extensions.Dmabuf == flag && extensions.Swapchain != flag
                    && request.Width == number && blit.TargetHeight == number && push.Color == default && sync.Signal == second
                    && format.ColorSpace == second && settings.Usage == second && retired.LinearSet == second;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a failed capabilities query never gives settings or copies, and always asks for a rebuild.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCapabilities_AreOnlyTrustedFromASuccessfulQuery()
    {
        var checkedCases = 0;
        var query = Gen.OneOf(Gen.Const(VkConstants.Success), Gen.Int);
        var side = Gen.Int[0, MostSide];
        Gen.Select(query, Gen.UInt, side, side).Sample(
            (queried, usage, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var capabilities = new byte[CapabilitiesBytes];
                BinaryPrimitives.WriteUInt32LittleEndian(capabilities.AsSpan(CurrentWidthOffset), (uint)width);
                BinaryPrimitives.WriteUInt32LittleEndian(capabilities.AsSpan(UsageOffset), usage);
                var succeeded = queried == VkConstants.Success;
                var copies = succeeded && (usage & VkEnums.ImageUsageTransferDestination) != 0;
                var settings = VulkanSurfaceAnswers.SettingsFrom(queried, capabilities, width, height);
                var rebuild = VulkanSurfaceAnswers.RebuildFrom(queried, VkEnums.OutOfDate, capabilities, new(width, height));
                return VulkanSwapchainSettings.TakesCopies(queried, capabilities) == copies && (succeeded || settings is null) && rebuild;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a swapchain is complete only when it has images and each has its semaphore.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySemaphores_CompleteASwapchainOnlyWhenAllAreMade()
    {
        var checkedCases = 0;
        Gen.ULong[0, 3].Array[MostImages].SelectMany(static semaphores => Gen.UInt[0, MostImages].Select(count => new Images(count, semaphores))).Sample(
            images =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var all = images.Count != 0;
                for (var i = 0; i < images.Count; i++)
                {
                    all &= images.Semaphores[i] != 0;
                }

                return VulkanSwapchainSettings.AllMade(images.Count, images.Semaphores) == all;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that later calls are made only when the earlier result allows them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResults_DecideWhichCallIsMadeNext()
    {
        var checkedCases = 0;
        var result = Gen.OneOf(Gen.Const(VkConstants.Success), Gen.Const(VkEnums.OutOfDate), Gen.Int);
        Gen.Select(result, result, Gen.OneOf(Gen.Const(0UL), Gen.ULong), Gen.Bool).Sample(
            (first, second, swapchain, flag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var ok = first == VkConstants.Success;
                return VkResults.FirstFailure(first, second) == (ok ? second : first)
                    && VkResults.WaitWhenTaken(first, second, static next => next) == (ok ? second : first)
                    && VulkanSwapchainSettings.RetryWhenStale(first, second, static next => next) == (first == VkEnums.OutOfDate ? second : first)
                    && VulkanSwapchainSettings.AcquireWhenBuilt(swapchain, second, static next => next) == (swapchain == 0 ? VkEnums.OutOfDate : second)
                    && VulkanSwapchainSettings.Both(flag, second, static next => next == VkConstants.Success) == (flag && second == VkConstants.Success)
                    && VkResults.IsDeviceLost(first) == (first == VkResultNames.DeviceLost)
                    && VulkanDescriptors.IsPoolFull(first) == (first is VkResultNames.OutOfPoolMemory or VkResultNames.FragmentedPool)
                    && BitOperations.PopCount(VulkanSwapchain.ChooseCompositeAlpha((uint)first)) == 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a dmabuf chain is only made with an export call, and only exportable answers are trusted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyExportAnswers_DecideWhetherFramesAreShared()
    {
        const uint ExportableFeature = 0x2;
        const int PropertiesBytes = 32;
        const int FeaturesOffset = 16;
        var checkedCases = 0;
        using var context = VulkanContext.TryCreate();
        Gen.Select(Gen.Int[-1, 0], Gen.UInt, Gen.UInt, Gen.Bool).Sample(
            (result, features, family, flag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var properties = new byte[PropertiesBytes];
                BinaryPrimitives.WriteUInt32LittleEndian(properties.AsSpan(FeaturesOffset), features);
                var release = VulkanDmabufChain.ReleaseToWindowSystem(family, flag);
                var made = context is null || MakesAChainOnlyWithAnExportCall(context, flag);
                return made && release.SourceQueueFamily == family && release.DestinationQueueFamily != family
                    && (!VulkanDmabufChain.Exportable(result, properties) || (result == VkConstants.Success && (features & ExportableFeature) != 0))
                    && !VulkanDmabufImages.SharesWhenExportable(false, null!, null!);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Makes chains with and without permission to export.</summary>
    /// <param name="context">The context.</param>
    /// <param name="canExport">Whether to allow exporting.</param>
    /// <returns>Whether only an available export call gave a chain.</returns>
    private static bool MakesAChainOnlyWithAnExportCall(VulkanContext context, bool canExport)
    {
        var window = new ScriptedDmabufWindow();
        using var chain = VulkanDmabufChain.TryCreate(context, window, canExport);
        using var none = VulkanDmabufChain.WithGetMemoryFd(context, window, default);
        return none is null && (chain is not null) == (canExport && VulkanMemoryFdFunction.Find(context).IsAvailable);
    }

    /// <summary>A swapchain's image count and semaphores.</summary>
    /// <param name="Count">The number of images.</param>
    /// <param name="Semaphores">The semaphores.</param>
    private sealed record Images(uint Count, ulong[] Semaphores);
}
