// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a swapchain reads what the driver reports about a window surface, using made-up reports.</summary>
public sealed class VulkanSwapchainSettingsTests
{
    /// <summary>The bytes of one VkSurfaceFormatKHR.</summary>
    private const int SurfaceFormatSize = 8;

    /// <summary>VK_FORMAT_R8G8B8A8_UNORM, a format other than the one the swapchain prefers.</summary>
    private const uint RgbaFormat = 37;

    /// <summary>VK_FORMAT_A2B10G10R10_UNORM_PACK32, another format the swapchain does not prefer.</summary>
    private const uint TenBitFormat = 64;

    /// <summary>The result VK_ERROR_SURFACE_LOST_KHR.</summary>
    private const int SurfaceLost = -1_000_000_000;

    /// <summary>The result VK_ERROR_OUT_OF_DATE_KHR.</summary>
    private const int OutOfDate = -1_000_001_004;

    /// <summary>The most formats a made-up report lists.</summary>
    private const int MaxReportFormats = 4;

    /// <summary>The fewest images the swapchain asks for.</summary>
    private const uint FewestImages = 2;

    /// <summary>An image count a surface might need.</summary>
    private const uint ThreeImages = 3;

    /// <summary>The bytes of a window surface's create info: two 64 bit handles end at byte 40.</summary>
    private const int SurfaceInfoSize = 40;

    /// <summary>The room the surface info test writes into, past the structure, so it can check nothing is written there.</summary>
    private const int SurfaceInfoRoom = 64;

    /// <summary>The offset of <c>pNext</c>, after the 32 bit structure type and its padding.</summary>
    private const int NextOffset = 8;

    /// <summary>The offset of <c>flags</c>.</summary>
    private const int FlagsOffset = 16;

    /// <summary>The offset of the display or module handle, after the flags and their padding.</summary>
    private const int OwnerOffset = 24;

    /// <summary>The offset of the window.</summary>
    private const int WindowOffset = 32;

    /// <summary>
    /// Verifies the window surface create info has the layout the Vulkan headers give <c>VkXlibSurfaceCreateInfoKHR</c> and
    /// <c>VkWin32SurfaceCreateInfoKHR</c> on 64 bit systems: the type at 0, a null <c>pNext</c> at 8, no flags at 16, the owner at 24
    /// and the window at 32, with zero padding and nothing written past byte 40, even into a buffer that held other bytes.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WriteWindowSurfaceInfo_MatchesTheVulkanLayout()
    {
        var checkedCases = 0;
        var type = Gen.OneOf(VkEnums.XlibSurfaceCreateInfoType, VkEnums.Win32SurfaceCreateInfoType);
        Gen.Select(type, Gen.ULong, Gen.ULong, Gen.Byte).Sample(
            (structureType, owner, window, stale) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var info = new byte[SurfaceInfoRoom];
                info.AsSpan().Fill(stale);
                VulkanSwapchain.WriteWindowSurfaceInfo(info, structureType, owner, window);
                var expected = new byte[SurfaceInfoRoom];
                BinaryPrimitives.WriteUInt32LittleEndian(expected, structureType);
                BinaryPrimitives.WriteUInt64LittleEndian(expected.AsSpan(NextOffset), 0);
                BinaryPrimitives.WriteUInt32LittleEndian(expected.AsSpan(FlagsOffset), 0);
                BinaryPrimitives.WriteUInt64LittleEndian(expected.AsSpan(OwnerOffset), owner);
                BinaryPrimitives.WriteUInt64LittleEndian(expected.AsSpan(WindowOffset), window);
                return info.AsSpan(0, SurfaceInfoSize).SequenceEqual(expected.AsSpan(0, SurfaceInfoSize)) && !info.AsSpan(SurfaceInfoSize).ContainsAnyExcept((byte)0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the queue presents only when the question was answered yes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsSupported_NeedsAYes()
    {
        await Assert.That(VulkanSwapchain.IsSupported(VkConstants.Success, 1)).IsTrue();
        await Assert.That(VulkanSwapchain.IsSupported(VkConstants.Success, 0)).IsFalse();
        await Assert.That(VulkanSwapchain.IsSupported(SurfaceLost, 1)).IsFalse();
    }

    /// <summary>Verifies an image is ready when it was handed out, even one that no longer matches the window exactly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsImageReady_AcceptsASuboptimalImage()
    {
        await Assert.That(VulkanSwapchain.IsImageReady(VkConstants.Success)).IsTrue();
        await Assert.That(VulkanSwapchain.IsImageReady(VkEnums.Suboptimal)).IsTrue();
        await Assert.That(VulkanSwapchain.IsImageReady(OutOfDate)).IsFalse();
        await Assert.That(VulkanSwapchain.IsImageReady(SurfaceLost)).IsFalse();
    }

    /// <summary>Verifies BGRA is chosen wherever it is listed, otherwise the first format, and BGRA when nothing is listed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseFormat_PrefersBgra()
    {
        await Assert.That(VulkanSwapchain.ChooseFormat(Formats(RgbaFormat, VkEnums.FormatB8G8R8A8Unorm))).IsEqualTo(VkEnums.FormatB8G8R8A8Unorm);
        await Assert.That(VulkanSwapchain.ChooseFormat(Formats(TenBitFormat, RgbaFormat))).IsEqualTo(TenBitFormat);
        await Assert.That(VulkanSwapchain.ChooseFormat([])).IsEqualTo(VkEnums.FormatB8G8R8A8Unorm);
    }

    /// <summary>Verifies the image count is at least two, at least what the surface needs, and at most what it allows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImageCount_StaysWithinTheSurfacesLimits()
    {
        await Assert.That(VulkanSwapchain.ImageCount(1, 0)).IsEqualTo(FewestImages);
        await Assert.That(VulkanSwapchain.ImageCount(ThreeImages, 0)).IsEqualTo(ThreeImages);
        await Assert.That(VulkanSwapchain.ImageCount(1, 1)).IsEqualTo(1U);
        await Assert.That(VulkanSwapchain.ImageCount(ThreeImages, ThreeImages)).IsEqualTo(ThreeImages);
    }

    /// <summary>Verifies any image limits a driver reports give a count within them, and any format list gives a format.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReport_GivesSettingsWithinIt()
    {
        await Assert.That(static () => Gen.Select(Gen.UInt, Gen.UInt).Sample(static (least, most) =>
        {
            var count = VulkanSwapchain.ImageCount(least, most);
            return count >= 1 && (most == 0 ? count >= least : count <= most);
        })).ThrowsNothing();
        await Assert.That(static () => Gen.Byte.Array[0, SurfaceFormatSize * MaxReportFormats].Sample(static formats =>
        {
            var chosen = VulkanSwapchain.ChooseFormat(formats);
            return chosen == VkEnums.FormatB8G8R8A8Unorm || (formats.Length >= SurfaceFormatSize && chosen == MemoryMarshal.Read<uint>(formats));
        })).ThrowsNothing();
    }

    /// <summary>Lays out VkSurfaceFormatKHR entries.</summary>
    /// <param name="formats">The formats.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Formats(params ReadOnlySpan<uint> formats)
    {
        var bytes = new byte[formats.Length * SurfaceFormatSize];
        for (var i = 0; i < formats.Length; i++)
        {
            MemoryMarshal.Write(bytes.AsSpan(i * SurfaceFormatSize), formats[i]);
        }

        return bytes;
    }
}
