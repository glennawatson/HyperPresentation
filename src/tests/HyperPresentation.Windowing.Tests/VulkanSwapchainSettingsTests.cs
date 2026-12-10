// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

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
