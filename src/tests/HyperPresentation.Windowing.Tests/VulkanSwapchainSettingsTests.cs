// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Numerics;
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

    /// <summary>The bytes of VkSurfaceCapabilitiesKHR.</summary>
    private const int CapabilitiesSize = 52;

    /// <summary>The number of 32 bit fields in VkSurfaceCapabilitiesKHR.</summary>
    private const int CapabilityWords = 13;

    /// <summary>The bytes of VkFormatProperties.</summary>
    private const int FormatPropertiesSize = 12;

    /// <summary>The offset of the fewest images in the capabilities.</summary>
    private const int MinImageCountOffset = 0;

    /// <summary>The offset of the most images in the capabilities.</summary>
    private const int MaxImageCountOffset = 4;

    /// <summary>The offset of the current extent in the capabilities.</summary>
    private const int CurrentExtentOffset = 8;

    /// <summary>The offset of the smallest extent in the capabilities.</summary>
    private const int MinExtentOffset = 16;

    /// <summary>The offset of the largest extent in the capabilities.</summary>
    private const int MaxExtentOffset = 24;

    /// <summary>The offset of the current transform in the capabilities.</summary>
    private const int CurrentTransformOffset = 40;

    /// <summary>The offset of the supported alpha modes in the capabilities.</summary>
    private const int SupportedAlphaOffset = 44;

    /// <summary>The offset of the supported usage bits in the capabilities.</summary>
    private const int SupportedUsageOffset = 48;

    /// <summary>The most images the made-up surface allows.</summary>
    private const uint MaxImages = 8;

    /// <summary>The width of the made-up surface.</summary>
    private const uint SurfaceWidth = 640;

    /// <summary>The height of the made-up surface.</summary>
    private const uint SurfaceHeight = 480;

    /// <summary>A side of the window the made-up caller asks for.</summary>
    private const int WindowSide = 100;

    /// <summary>The smallest side of a made-up surface that takes the window's size.</summary>
    private const uint SmallestSide = 16;

    /// <summary>The largest side of a made-up surface that takes the window's size.</summary>
    private const uint LargestSide = 1000;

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
        var pointer = Gen.Long.Select(static value => (nint)value);
        Gen.Select(type, pointer, pointer, Gen.Byte).Sample(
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
                BinaryPrimitives.WriteUInt64LittleEndian(expected.AsSpan(OwnerOffset), (ulong)owner);
                BinaryPrimitives.WriteUInt64LittleEndian(expected.AsSpan(WindowOffset), (ulong)window);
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

    /// <summary>Verifies a surface that reports its own size keeps it, whatever size the window asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSettings_KeepsTheSurfacesOwnSize()
    {
        var settings = VulkanSwapchain.ChooseSettings(Capabilities(), WindowSide, WindowSide);

        await Assert.That(settings!.Value.Width).IsEqualTo(SurfaceWidth);
        await Assert.That(settings.Value.Height).IsEqualTo(SurfaceHeight);
    }

    /// <summary>Verifies a surface that takes the window's size is given that size, kept between the smallest and largest it allows.</summary>
    /// <param name="width">The width the window asked for.</param>
    /// <param name="height">The height the window asked for.</param>
    /// <param name="expectedWidth">The width the swapchain is made with.</param>
    /// <param name="expectedHeight">The height the swapchain is made with.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(500, 400, 500U, 400U)]
    [Arguments(5000, 2, 1000U, 16U)]
    [Arguments(2, 5000, 16U, 1000U)]
    public async Task ChooseSettings_ClampsTheWindowSizeWhenTheSurfaceTakesIt(int width, int height, uint expectedWidth, uint expectedHeight)
    {
        var capabilities = Capabilities();
        Put(capabilities, CurrentExtentOffset, VkEnums.UndefinedExtent);
        Put(capabilities, CurrentExtentOffset + sizeof(uint), VkEnums.UndefinedExtent);
        Put(capabilities, MinExtentOffset, SmallestSide);
        Put(capabilities, MinExtentOffset + sizeof(uint), SmallestSide);
        Put(capabilities, MaxExtentOffset, LargestSide);
        Put(capabilities, MaxExtentOffset + sizeof(uint), LargestSide);

        var settings = VulkanSwapchain.ChooseSettings(capabilities, width, height);

        await Assert.That(settings!.Value.Width).IsEqualTo(expectedWidth);
        await Assert.That(settings.Value.Height).IsEqualTo(expectedHeight);
    }

    /// <summary>Verifies a surface that reports its smallest side larger than its largest is still given a side, the largest. The fuzz test found this.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSettings_WithBackwardsLimits_UsesTheLargest()
    {
        var capabilities = Capabilities();
        Put(capabilities, CurrentExtentOffset, VkEnums.UndefinedExtent);
        Put(capabilities, CurrentExtentOffset + sizeof(uint), VkEnums.UndefinedExtent);
        Put(capabilities, MinExtentOffset, LargestSide);
        Put(capabilities, MinExtentOffset + sizeof(uint), LargestSide);
        Put(capabilities, MaxExtentOffset, SmallestSide);
        Put(capabilities, MaxExtentOffset + sizeof(uint), SmallestSide);

        var settings = VulkanSwapchain.ChooseSettings(capabilities, WindowSide, WindowSide);

        await Assert.That(settings!.Value.Width).IsEqualTo(SmallestSide);
        await Assert.That(settings.Value.Height).IsEqualTo(SmallestSide);
    }

    /// <summary>Verifies a surface with no size, such as a minimised window, has no swapchain.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSettings_WithoutASize_GivesNothing()
    {
        var capabilities = Capabilities();
        Put(capabilities, CurrentExtentOffset, 0);
        Put(capabilities, CurrentExtentOffset + sizeof(uint), 0);

        await Assert.That(VulkanSwapchain.ChooseSettings(capabilities, WindowSide, WindowSide)).IsNull();
    }

    /// <summary>Verifies a surface whose images cannot be copied into has no swapchain, as frames could not reach it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSettings_WithoutCopyUsage_GivesNothing()
    {
        var capabilities = Capabilities();
        Put(capabilities, SupportedUsageOffset, 0);

        await Assert.That(VulkanSwapchain.ChooseSettings(capabilities, WindowSide, WindowSide)).IsNull();
        await Assert.That(VulkanSwapchain.SupportsTransferDestination(capabilities)).IsFalse();
    }

    /// <summary>Verifies the settings carry the surface's own transform, an alpha mode it supports and the copy usage.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSettings_UsesWhatTheSurfaceSupports()
    {
        const uint rotated = 0x10;
        var capabilities = Capabilities();
        Put(capabilities, CurrentTransformOffset, rotated);
        Put(capabilities, SupportedAlphaOffset, VkEnums.CompositeAlphaInherit);
        Put(capabilities, MinImageCountOffset, ThreeImages);

        var settings = VulkanSwapchain.ChooseSettings(capabilities, WindowSide, WindowSide)!.Value;

        await Assert.That(settings.Transform).IsEqualTo(rotated);
        await Assert.That(settings.CompositeAlpha).IsEqualTo(VkEnums.CompositeAlphaInherit);
        await Assert.That(settings.ImageCount).IsEqualTo(ThreeImages);
        await Assert.That(settings.Usage).IsEqualTo(VkEnums.ImageUsageTransferDestination);
    }

    /// <summary>Verifies opaque is preferred, and otherwise the first alpha mode the surface lists.</summary>
    /// <param name="supported">The alpha modes the surface lists.</param>
    /// <param name="expected">The mode chosen.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkEnums.CompositeAlphaOpaque | VkEnums.CompositeAlphaInherit, VkEnums.CompositeAlphaOpaque)]
    [Arguments(VkEnums.CompositeAlphaPreMultiplied | VkEnums.CompositeAlphaPostMultiplied, VkEnums.CompositeAlphaPreMultiplied)]
    [Arguments(VkEnums.CompositeAlphaPostMultiplied | VkEnums.CompositeAlphaInherit, VkEnums.CompositeAlphaPostMultiplied)]
    [Arguments(VkEnums.CompositeAlphaInherit, VkEnums.CompositeAlphaInherit)]
    [Arguments(0U, VkEnums.CompositeAlphaOpaque)]
    public async Task ChooseCompositeAlpha_PrefersOpaque(uint supported, uint expected) =>
        await Assert.That(VulkanSwapchain.ChooseCompositeAlpha(supported)).IsEqualTo(expected);

    /// <summary>Verifies a format can take a blit only when its optimal tiling features say so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SupportsBlitDestination_ReadsTheOptimalTilingFeatures()
    {
        var formatProperties = new byte[FormatPropertiesSize];
        await Assert.That(VulkanSwapchain.SupportsBlitDestination(formatProperties)).IsFalse();

        // The linear tiling features come first, and must not count.
        Put(formatProperties, 0, VkEnums.FormatFeatureBlitDestination);
        await Assert.That(VulkanSwapchain.SupportsBlitDestination(formatProperties)).IsFalse();

        Put(formatProperties, sizeof(uint), VkEnums.FormatFeatureBlitDestination);
        await Assert.That(VulkanSwapchain.SupportsBlitDestination(formatProperties)).IsTrue();
    }

    /// <summary>Verifies an out of date swapchain is always made again, and a suboptimal one only when the surface's size differs from the images'.</summary>
    /// <param name="result">The result of the acquire or present call.</param>
    /// <param name="surfaceWidth">The width the surface reports, or the undefined marker.</param>
    /// <param name="rebuilds">Whether the swapchain is made again.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkConstants.Success, 640U, false)]
    [Arguments(OutOfDate, 640U, true)]
    [Arguments(OutOfDate, VkEnums.UndefinedExtent, true)]
    [Arguments(VkEnums.Suboptimal, 640U, false)]
    [Arguments(VkEnums.Suboptimal, 800U, true)]
    [Arguments(VkEnums.Suboptimal, VkEnums.UndefinedExtent, false)]
    [Arguments(SurfaceLost, 800U, false)]
    public async Task NeedsRebuild_IgnoresASuboptimalSurfaceOfTheSameSize(int result, uint surfaceWidth, bool rebuilds)
    {
        var capabilities = Capabilities();
        Put(capabilities, CurrentExtentOffset, surfaceWidth);
        Put(capabilities, CurrentExtentOffset + sizeof(uint), surfaceWidth == VkEnums.UndefinedExtent ? VkEnums.UndefinedExtent : SurfaceHeight);

        await Assert.That(VulkanSwapchain.NeedsRebuild(result, capabilities, (int)SurfaceWidth, (int)SurfaceHeight)).IsEqualTo(rebuilds);
    }

    /// <summary>Verifies a suboptimal surface of the same width and a different height is made again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NeedsRebuild_NoticesAChangeOfHeightAlone()
    {
        var capabilities = Capabilities();
        Put(capabilities, CurrentExtentOffset + sizeof(uint), SurfaceHeight + 1);

        await Assert.That(VulkanSwapchain.NeedsRebuild(VkEnums.Suboptimal, capabilities, (int)SurfaceWidth, (int)SurfaceHeight)).IsTrue();
    }

    /// <summary>Verifies the colour space of the chosen format is the one the surface listed with it, not a default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseSurfaceFormat_KeepsTheColorSpaceOfTheChosenFormat()
    {
        const uint hdrSpace = 1_000_104_001;
        var formats = new byte[SurfaceFormatSize + SurfaceFormatSize];
        Put(formats, 0, RgbaFormat);
        Put(formats, sizeof(uint), 0);
        Put(formats, SurfaceFormatSize, VkEnums.FormatB8G8R8A8Unorm);
        Put(formats, SurfaceFormatSize + sizeof(uint), hdrSpace);

        await Assert.That(VulkanSwapchain.ChooseSurfaceFormat(formats)).IsEqualTo(new(VkEnums.FormatB8G8R8A8Unorm, hdrSpace));
        await Assert.That(VulkanSwapchain.ChooseSurfaceFormat(formats.AsSpan(0, SurfaceFormatSize))).IsEqualTo(new(RgbaFormat, 0));
        await Assert.That(VulkanSwapchain.ChooseSurfaceFormat([])).IsEqualTo(new(VkEnums.FormatB8G8R8A8Unorm, 0));
    }

    /// <summary>Verifies any capabilities a driver could report give no settings, or settings within what it reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCapabilities_GiveNoSettingsOrSettingsWithinThem()
    {
        var checkedCases = 0;
        var edge = Gen.Frequency((1, Gen.Const(0U)), (1, Gen.Const(uint.MaxValue)), (FuzzCounts.Common, Gen.UInt[0, 2000]));
        Gen.Select(edge.Array[CapabilityWords], Gen.Int[-10, 3000], Gen.Int[-10, 3000]).Sample(
            (words, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var capabilities = new byte[CapabilitiesSize];
                MemoryMarshal.AsBytes(words.AsSpan()).CopyTo(capabilities);
                var settings = VulkanSwapchain.ChooseSettings(capabilities, width, height);
                var hasUsage = VulkanSwapchain.SupportsTransferDestination(capabilities);
                return settings is not { } chosen
                    || (hasUsage && chosen.Width != 0 && chosen.Height != 0 && chosen.ImageCount >= 1 && BitOperations.PopCount(chosen.CompositeAlpha) == 1);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Lays out VkSurfaceCapabilitiesKHR for a plain surface: two to eight images, its own 640 by 480 size, copy usage and opaque alpha.</summary>
    /// <returns>The bytes.</returns>
    private static byte[] Capabilities()
    {
        var bytes = new byte[CapabilitiesSize];
        Put(bytes, MinImageCountOffset, 1);
        Put(bytes, MaxImageCountOffset, MaxImages);
        Put(bytes, CurrentExtentOffset, SurfaceWidth);
        Put(bytes, CurrentExtentOffset + sizeof(uint), SurfaceHeight);
        Put(bytes, SupportedAlphaOffset, VkEnums.CompositeAlphaOpaque);
        Put(bytes, SupportedUsageOffset, VkEnums.ImageUsageTransferDestination);
        return bytes;
    }

    /// <summary>Writes a 32 bit field.</summary>
    /// <param name="bytes">The bytes of the structure.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <param name="value">The value.</param>
    private static void Put(byte[] bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset), value);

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
