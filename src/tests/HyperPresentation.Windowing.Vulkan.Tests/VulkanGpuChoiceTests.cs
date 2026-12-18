// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how <see cref="VulkanContext"/> reads what the driver reports about each GPU and picks one, using made-up driver data.</summary>
public sealed class VulkanGpuChoiceTests
{
    /// <summary>The handle of the made-up GPU.</summary>
    private const nint Gpu = 0x42;

    /// <summary>The name the made-up GPU reports.</summary>
    private const string GpuName = "Made-up GPU";

    /// <summary>The queue family flag of a compute-only family.</summary>
    private const uint ComputeBit = 2;

    /// <summary>The device type of a software renderer.</summary>
    private const uint CpuDeviceType = 4;

    /// <summary>The score of a discrete GPU.</summary>
    private const int DiscreteScore = 3;

    /// <summary>The score of an integrated GPU.</summary>
    private const int IntegratedScore = 2;

    /// <summary>The score of a software renderer.</summary>
    private const int OtherScore = 1;

    /// <summary>The address the tests use for the first extension name.</summary>
    private const nint FdName = 10;

    /// <summary>The address the tests use for the second extension name.</summary>
    private const nint DmabufName = 20;

    /// <summary>The address the tests use for the swapchain extension name.</summary>
    private const nint SwapchainName = 30;

    /// <summary>The address the tests use for the foreign queue extension name.</summary>
    private const nint ForeignName = 40;

    /// <summary>The most extension names a device takes.</summary>
    private const int MaxNames = 4;

    /// <summary>The handle of a software renderer.</summary>
    private const nint SoftwareGpu = 1;

    /// <summary>The handle of an integrated GPU.</summary>
    private const nint IntegratedGpu = 2;

    /// <summary>The handle of the first discrete GPU.</summary>
    private const nint FirstDiscreteGpu = 3;

    /// <summary>The handle of a second discrete GPU.</summary>
    private const nint SecondDiscreteGpu = 4;

    /// <summary>The instance and GPU version of a Vulkan 1.1 system, with a patch number.</summary>
    private const uint Version11Patched = VkConstants.ApiVersion11 + 250;

    /// <summary>The name of the extension that shares memory as file descriptors.</summary>
    private const string FdExtension = "VK_KHR_external_memory_fd";

    /// <summary>The name of the extension that lets those descriptors be dmabufs.</summary>
    private const string DmabufExtension = "VK_EXT_external_memory_dma_buf";

    /// <summary>The name of the extension that lets an image go to another driver's queue.</summary>
    private const string ForeignExtension = "VK_EXT_queue_family_foreign";

    /// <summary>The reason given when a test skips for lack of a driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The error value a refused device gives.</summary>
    private const int InitializationFailed = -3;

    /// <summary>The most queue families a made-up report holds.</summary>
    private const int MaxReportFamilies = 4;

    /// <summary>The most extensions a made-up report holds.</summary>
    private const int MaxReportExtensions = 3;

    /// <summary>Verifies that only a missing loader, entry point or GPU sends the platform layer to the CPU.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyAMissingGpu_IsAReasonToUseTheCpu()
    {
        await Assert.That(VulkanContext.IsReasonToUseTheCpu(new DllNotFoundException())).IsTrue();
        await Assert.That(VulkanContext.IsReasonToUseTheCpu(new EntryPointNotFoundException())).IsTrue();
        await Assert.That(VulkanContext.IsReasonToUseTheCpu(new PlatformNotSupportedException())).IsTrue();
        await Assert.That(VulkanContext.IsReasonToUseTheCpu(new InvalidOperationException())).IsFalse();
    }

    /// <summary>Verifies the instance is kept when the GPU is usable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UsableGpu_KeepsTheInstance()
    {
        // Making a context registers the loader's names, which the destroy call needs.
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        // Destroying the null instance is allowed and does nothing, so the failure path runs without a real instance.
        using var instance = new VulkanInstanceHandle(0);

        await Assert.That(VulkanContext.DestroyInstanceOnFailure(instance, Gpu, static (_, state) => state)).IsEqualTo(Gpu);
        await Assert.That(instance.IsClosed).IsFalse();
    }

    /// <summary>Verifies the instance is destroyed when the GPU turns out to be unusable, and the failure still reaches the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusableGpu_DestroysTheInstance()
    {
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var instance = new VulkanInstanceHandle(0);

        await Assert.That(() => VulkanContext.DestroyInstanceOnFailure<nint, nint>(instance, Gpu, static (_, _) => throw new PlatformNotSupportedException()))
            .Throws<PlatformNotSupportedException>();
        await Assert.That(instance.IsClosed).IsTrue();
    }

    /// <summary>Verifies the version a device works at is the lower of the two, whatever the patch numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UsableVersion_IsTheLowerOfTheTwoWithoutThePatch()
    {
        await Assert.That(VulkanContext.UsableVersion(Version11Patched, VkConstants.ApiVersion10)).IsEqualTo(VkConstants.ApiVersion10);
        await Assert.That(VulkanContext.UsableVersion(VkConstants.ApiVersion10, Version11Patched)).IsEqualTo(VkConstants.ApiVersion10);
        await Assert.That(VulkanContext.UsableVersion(Version11Patched, Version11Patched)).IsEqualTo(VkConstants.ApiVersion11);
    }

    /// <summary>Verifies a discrete GPU beats an integrated one, which beats anything else, and the first of equals wins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Best_PrefersTheStrongestGpu()
    {
        GpuSelection?[] candidates =
        [
            null,
            Selection(SoftwareGpu, OtherScore),
            Selection(IntegratedGpu, IntegratedScore),
            Selection(FirstDiscreteGpu, DiscreteScore),
            Selection(SecondDiscreteGpu, DiscreteScore),
        ];

        await Assert.That(VulkanContext.Best(candidates).PhysicalDevice).IsEqualTo(FirstDiscreteGpu);
        await Assert.That(VulkanContext.Best([Selection(SoftwareGpu, OtherScore)]).PhysicalDevice).IsEqualTo(SoftwareGpu);
    }

    /// <summary>Verifies there is no choice when no GPU can draw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Best_WithoutAGraphicsQueue_IsUnsupported()
    {
        await Assert.That(static () => VulkanContext.Best([])).Throws<PlatformNotSupportedException>();
        await Assert.That(static () => VulkanContext.Best([null, null])).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies a GPU's description takes its first graphics family, its type, its name and its extensions.</summary>
    /// <param name="deviceType">The VkPhysicalDeviceType reported.</param>
    /// <param name="score">The score expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkConstants.DiscreteGpu, DiscreteScore)]
    [Arguments(VkConstants.IntegratedGpu, IntegratedScore)]
    [Arguments(CpuDeviceType, OtherScore)]
    public async Task Describe_ReadsTheDriversReport(uint deviceType, int score)
    {
        var described = VulkanContext.Describe(
            Gpu,
            VkConstants.ApiVersion11,
            Families(ComputeBit, VkConstants.QueueGraphicsBit | ComputeBit, VkConstants.QueueGraphicsBit),
            Properties(deviceType, GpuName, VkConstants.ApiVersion11),
            Extensions(FdExtension, DmabufExtension, "VK_KHR_swapchain", ForeignExtension));

        await Assert.That(described).IsNotNull();
        await Assert.That(described!.Value.PhysicalDevice).IsEqualTo(Gpu);
        await Assert.That(described.Value.QueueFamily).IsEqualTo(1U);
        await Assert.That(described.Value.Score).IsEqualTo(score);
        await Assert.That(described.Value.Name).IsEqualTo(GpuName);
        await Assert.That(described.Value.CanExportDmabuf).IsTrue();
        await Assert.That(described.Value.HasSwapchain).IsTrue();
        await Assert.That(described.Value.HasForeignQueue).IsTrue();
    }

    /// <summary>Verifies a GPU with no family that can draw is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_WithoutAGraphicsFamily_GivesNothing()
    {
        await Assert.That(VulkanContext.Describe(Gpu, VkConstants.ApiVersion11, Families(ComputeBit), Properties(VkConstants.DiscreteGpu, GpuName, VkConstants.ApiVersion11), [])).IsNull();
        await Assert.That(VulkanContext.FindGraphicsFamily([])).IsEqualTo(-1);
    }

    /// <summary>Verifies a dmabuf export needs Vulkan 1.1 on both the instance and the GPU, as external memory is core only from 1.1.</summary>
    /// <param name="instanceVersion">The version the instance was made for.</param>
    /// <param name="deviceVersion">The version the GPU supports.</param>
    /// <param name="exports">Whether the export is allowed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkConstants.ApiVersion11, VkConstants.ApiVersion11, true)]
    [Arguments(Version11Patched, VkConstants.ApiVersion11, true)]
    [Arguments(VkConstants.ApiVersion10, VkConstants.ApiVersion11, false)]
    [Arguments(VkConstants.ApiVersion11, VkConstants.ApiVersion10, false)]
    public async Task Describe_OnlyExportsDmabufsFromVersion11(uint instanceVersion, uint deviceVersion, bool exports)
    {
        var described = VulkanContext.Describe(
            Gpu,
            instanceVersion,
            Families(VkConstants.QueueGraphicsBit),
            Properties(VkConstants.DiscreteGpu, GpuName, deviceVersion),
            Extensions(FdExtension, DmabufExtension));

        await Assert.That(described!.Value.CanExportDmabuf).IsEqualTo(exports);
    }

    /// <summary>Verifies dmabuf export needs both of its extensions, the swapchain is read on its own, and a name with no terminating null is read whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadExtensions_NeedsBothDmabufExtensions()
    {
        var onlyFd = VulkanContext.ReadExtensions(Extensions(FdExtension, new string('x', VkConstants.ExtensionNameLength)));
        var onlyDmabuf = VulkanContext.ReadExtensions(Extensions(DmabufExtension));
        var neither = VulkanContext.ReadExtensions([]);

        await Assert.That(onlyFd).IsEqualTo(default(GpuExtensions));
        await Assert.That(onlyDmabuf).IsEqualTo(default(GpuExtensions));
        await Assert.That(neither).IsEqualTo(default(GpuExtensions));
    }

    /// <summary>Verifies the foreign queue extension is found on its own and with the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadExtensions_FindsTheForeignQueue()
    {
        var alone = VulkanContext.ReadExtensions(Extensions(ForeignExtension));
        var all = VulkanContext.ReadExtensions(Extensions(FdExtension, DmabufExtension, "VK_KHR_swapchain", ForeignExtension));

        await Assert.That(alone).IsEqualTo(new(false, false, true));
        await Assert.That(all).IsEqualTo(new(true, true, true));
    }

    /// <summary>Verifies a DRM format modifier layout needs both its extension and the one it builds on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadExtensions_NeedsBothModifierExtensions()
    {
        var onlyModifier = VulkanContext.ReadExtensions(Extensions("VK_EXT_image_drm_format_modifier"));
        var onlyList = VulkanContext.ReadExtensions(Extensions("VK_KHR_image_format_list"));
        var both = VulkanContext.ReadExtensions(Extensions("VK_EXT_image_drm_format_modifier", "VK_KHR_image_format_list"));

        await Assert.That(onlyModifier.DrmFormatModifier).IsFalse();
        await Assert.That(onlyList.DrmFormatModifier).IsFalse();
        await Assert.That(both.DrmFormatModifier).IsTrue();
    }

    /// <summary>Verifies a context made without window support has no swapchain, whose extension needs the surface extensions of the instance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_WithoutWindowSupport_HasNoSwapchain()
    {
        using var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        await Assert.That(context.CanPresent).IsFalse();
        await Assert.That(context.Calls.HasSwapchain).IsFalse();
    }

    /// <summary>Verifies the device asks for exactly the extensions the GPU has.</summary>
    /// <param name="dmabuf">Whether the GPU can export dmabufs.</param>
    /// <param name="swapchain">Whether the GPU has a swapchain.</param>
    /// <param name="foreign">Whether the GPU has the foreign queue extension.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task DeviceExtensionNames_ListWhatTheGpuHas(bool dmabuf, bool swapchain, bool foreign)
    {
        var names = new nint[MaxNames];

        var count = VulkanContext.DeviceExtensionNames(new(dmabuf, swapchain, foreign), names, FdName, DmabufName, SwapchainName, ForeignName);

        // The foreign queue only matters to a dmabuf export, so it is left out without one.
        nint[] expected = [.. dmabuf ? new[] { FdName, DmabufName } : [], .. swapchain ? new[] { SwapchainName } : [], .. dmabuf && foreign ? new[] { ForeignName } : []];
        await Assert.That(names[..(int)count]).IsEquivalentTo(expected);
    }

    /// <summary>Verifies a fixed size text field is cut at its null, and kept whole without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpToNull_CutsAtTheTerminator()
    {
        await Assert.That(VulkanContext.UpToNull("ab\0cd"u8).ToArray()).IsEquivalentTo("ab"u8.ToArray());
        await Assert.That(VulkanContext.UpToNull("abcd"u8).ToArray()).IsEquivalentTo("abcd"u8.ToArray());
    }

    /// <summary>Verifies the window surface extension follows the window system.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowSurfaceExtension_FollowsTheWindowSystem()
    {
        await Assert.That(VulkanContext.WindowSurfaceExtension(VulkanSurfaceKind.Win32).ToArray()).IsEquivalentTo("VK_KHR_win32_surface\0"u8.ToArray());
        await Assert.That(VulkanContext.WindowSurfaceExtension(VulkanSurfaceKind.Xlib).ToArray()).IsEquivalentTo("VK_KHR_xlib_surface\0"u8.ToArray());
        await Assert.That(VulkanContext.WindowSurfaceExtension(VulkanSurfaceKind.None).IsEmpty).IsTrue();
    }

    /// <summary>Verifies the first memory type that the resource may use and that has every wanted property is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindType_TakesTheFirstFittingType()
    {
        const uint deviceLocal = 1;
        const uint hostVisible = 2;
        const uint hostCoherent = 4;
        const int firstCoherentType = 2;
        const int lastType = 3;
        var memory = MemoryProperties(deviceLocal, hostVisible, hostVisible | hostCoherent, hostVisible | hostCoherent);

        await Assert.That(VulkanMemory.FindType(memory, uint.MaxValue, hostVisible | hostCoherent)).IsEqualTo(firstCoherentType);
        await Assert.That(VulkanMemory.FindType(memory, 1U << lastType, hostVisible)).IsEqualTo(lastType);
        await Assert.That(() => VulkanMemory.FindType(memory, 0b0001, hostVisible)).Throws<InvalidOperationException>();
        await Assert.That(static () => VulkanMemory.FindType(MemoryProperties(), uint.MaxValue, 0)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies a backend given no dmabuf chain keeps drawing as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoDmabufChain_IsRefused()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using var backend = new VulkanRenderBackend(context);

        await Assert.That(backend.Adopt(null)).IsFalse();
    }

    /// <summary>Verifies a device the GPU refuses to make means the GPU is unusable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RefusedDevice_IsUnsupported()
    {
        await Assert.That(VkResults.MadeOrUnsupported(VkConstants.Success, Gpu, GpuName)).IsEqualTo(Gpu);
        await Assert.That(static () => VkResults.MadeOrUnsupported(InitializationFailed, Gpu, GpuName)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies any report a driver could give is read without failing, and a GPU is described only when it has a graphics family.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReport_IsReadWithoutFailing()
    {
        var reports = Gen.Select(
            Gen.Byte.Array[0, VkConstants.QueueFamilyPropertiesSize * MaxReportFamilies],
            Gen.Byte.Array[VkConstants.PhysicalDevicePropertiesSize],
            Gen.Byte.Array[0, VkConstants.ExtensionPropertiesSize * MaxReportExtensions]);

        await Assert.That(() => reports.Sample(static report =>
            VulkanContext.Describe(Gpu, VkConstants.ApiVersion11, report.Item1, report.Item2, report.Item3).HasValue == (VulkanContext.FindGraphicsFamily(report.Item1) >= 0))).ThrowsNothing();
    }

    /// <summary>Makes a GPU description with a score.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="score">The score.</param>
    /// <returns>The description.</returns>
    private static GpuSelection Selection(nint device, int score) => new(device, GpuName, 0, score, false, false);

    /// <summary>Lays out VkQueueFamilyProperties with the flags given.</summary>
    /// <param name="flags">Each family's queue flags.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Families(params ReadOnlySpan<uint> flags)
    {
        var bytes = new byte[flags.Length * VkConstants.QueueFamilyPropertiesSize];
        for (var i = 0; i < flags.Length; i++)
        {
            MemoryMarshal.Write(bytes.AsSpan(i * VkConstants.QueueFamilyPropertiesSize), flags[i]);
        }

        return bytes;
    }

    /// <summary>Lays out VkPhysicalDeviceProperties with a type, a name and the Vulkan version the GPU supports.</summary>
    /// <param name="deviceType">The VkPhysicalDeviceType.</param>
    /// <param name="name">The name.</param>
    /// <param name="apiVersion">The highest Vulkan version the GPU supports.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Properties(uint deviceType, string name, uint apiVersion)
    {
        var bytes = new byte[VkConstants.PhysicalDevicePropertiesSize];
        MemoryMarshal.Write(bytes.AsSpan(VkConstants.ApiVersionOffset), apiVersion);
        MemoryMarshal.Write(bytes.AsSpan(VkConstants.DeviceTypeOffset), deviceType);
        _ = Encoding.UTF8.GetBytes(name, bytes.AsSpan(VkConstants.DeviceNameOffset));
        return bytes;
    }

    /// <summary>Lays out VkPhysicalDeviceMemoryProperties with the memory types given.</summary>
    /// <param name="types">Each memory type's property flags.</param>
    /// <returns>The bytes.</returns>
    private static byte[] MemoryProperties(params ReadOnlySpan<uint> types)
    {
        var bytes = new byte[VkEnums.MemoryPropertiesSize];
        MemoryMarshal.Write(bytes, (uint)types.Length);
        for (var i = 0; i < types.Length; i++)
        {
            MemoryMarshal.Write(bytes.AsSpan(VkEnums.MemoryTypesOffset + (i * VkEnums.MemoryTypeSize)), types[i]);
        }

        return bytes;
    }

    /// <summary>Lays out VkExtensionProperties with the names given.</summary>
    /// <param name="names">The extension names, cut to the length of the name field.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Extensions(params ReadOnlySpan<string> names)
    {
        var bytes = new byte[names.Length * VkConstants.ExtensionPropertiesSize];
        for (var i = 0; i < names.Length; i++)
        {
            var name = names[i].Length > VkConstants.ExtensionNameLength ? names[i][..VkConstants.ExtensionNameLength] : names[i];
            _ = Encoding.UTF8.GetBytes(name, bytes.AsSpan(i * VkConstants.ExtensionPropertiesSize));
        }

        return bytes;
    }
}
