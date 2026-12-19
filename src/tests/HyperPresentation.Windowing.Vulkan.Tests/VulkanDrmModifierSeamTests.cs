// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the choices a context and a dmabuf chain make for a GPU that lays shared images out as a DRM format modifier says, with made-up
/// GPUs, as a test machine's own GPU gives only one of the answers.
/// </summary>
public sealed class VulkanDrmModifierSeamTests
{
    /// <summary>The handle of the made-up GPU.</summary>
    private const nint Gpu = 0x42;

    /// <summary>The name of the made-up GPU.</summary>
    private const string GpuName = "Made-up GPU";

    /// <summary>The address the tests use for the image format list extension name.</summary>
    private const nint ImageFormatListName = 50;

    /// <summary>The address the tests use for the DRM format modifier extension name.</summary>
    private const nint ModifierName = 60;

    /// <summary>The names the tests have room for.</summary>
    private const int Room = 6;

    /// <summary>The most names written before the modifier ones.</summary>
    private const int MostBefore = 4;

    /// <summary>The names the modifier extensions add.</summary>
    private const uint Added = 2;

    /// <summary>The size of the list the chain is asked for.</summary>
    private const int ListSize = 16;

    /// <summary>The queue family of the made-up GPU.</summary>
    private const uint Family = 0;

    /// <summary>The score of the made-up GPU.</summary>
    private const int Score = 1;

    /// <summary>Verifies shared images use a modifier only when the GPU exports dmabufs and has the modifier extensions.</summary>
    /// <param name="exports">Whether the GPU exports dmabufs.</param>
    /// <param name="hasModifier">Whether the GPU has the modifier extensions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task UsesDrmFormatModifier_NeedsBothTheExportAndTheExtensions(bool exports, bool hasModifier)
    {
        var selection = GpuWith(exports, hasModifier);

        await Assert.That(selection.UsesDrmFormatModifier).IsEqualTo(exports && hasModifier);
    }

    /// <summary>Verifies the modifier extensions are named only for a GPU that uses them, after the names already there.</summary>
    /// <param name="exports">Whether the GPU exports dmabufs.</param>
    /// <param name="hasModifier">Whether the GPU has the modifier extensions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task DrmModifierExtensionNames_AreAddedOnlyWhenTheGpuUsesThem(bool exports, bool hasModifier)
    {
        var names = new nint[Room];

        var count = VulkanContext.DrmModifierExtensionNames(GpuWith(exports, hasModifier), names, 1, ImageFormatListName, ModifierName);

        if (exports && hasModifier)
        {
            await Assert.That(count).IsEqualTo(1 + Added);
            await Assert.That(names[1..(int)count]).IsEquivalentTo([ImageFormatListName, ModifierName]);
        }
        else
        {
            await Assert.That(count).IsEqualTo(1U);
            await Assert.That(names).IsEquivalentTo(new nint[Room]);
        }
    }

    /// <summary>Fuzzes the names: any count, and any GPU, keeps the names written before and adds two or none.</summary>
    [Test]
    [Category("Fuzz")]
    public void DrmModifierExtensionNames_AnyGpu_KeepWhatWasWritten() =>
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Int[0, MostBefore]).Sample(
            static (exports, hasModifier, before) =>
            {
                var names = new nint[Room];
                Array.Fill(names, 1, 0, before);

                var count = VulkanContext.DrmModifierExtensionNames(GpuWith(exports, hasModifier), names, (uint)before, ImageFormatListName, ModifierName);

                var uses = exports && hasModifier;
                return count == (uint)before + (uses ? Added : 0U)
                    && Array.TrueForAll(names[..before], static name => name == 1)
                    && (!uses || (names[before] == ImageFormatListName && names[before + 1] == ModifierName));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies the list of modifiers is chained to an image only when a modifier lays the image out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ModifierChain_IsTheListOrNothing()
    {
        var list = new byte[ListSize];

        await Assert.That(VulkanDmabufSharing.ModifierChain(false, list)).IsEqualTo(0);
        await Assert.That(VulkanDmabufSharing.ModifierChain(true, list)).IsNotEqualTo(0);
    }

    /// <summary>Verifies a modifier lays an image out in its own tiling, and the aspect read for the pixels' start follows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiling_AndTheAspectRead_FollowTheModifier()
    {
        await Assert.That(VulkanDmabufSharing.Tiling(true)).IsNotEqualTo(VulkanDmabufSharing.Tiling(false));
        await Assert.That(VulkanDmabufSharing.ExportedAspect(true)).IsNotEqualTo(VulkanDmabufSharing.ExportedAspect(false));
    }

    /// <summary>Verifies a swapchain call on a device made without the extension is refused, and one with it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequireSwapchain_RefusesADeviceWithoutTheExtension()
    {
        VulkanRequirements.RequireSwapchain(true);

        await Assert.That(static () => VulkanRequirements.RequireSwapchain(false)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Verifies a Windows context finds no descriptor function, whatever its device, as a Windows handle is not a Linux descriptor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FindForSurface_OnWindows_IsNotAvailable()
    {
        var found = VulkanMemoryFdFunction.FindForSurface(VulkanSurfaceKind.Win32, 0);

        await Assert.That(found.IsAvailable).IsFalse();
    }

    /// <summary>Makes a GPU with the given answers.</summary>
    /// <param name="exports">Whether it exports dmabufs.</param>
    /// <param name="hasModifier">Whether it has the modifier extensions.</param>
    /// <returns>The GPU.</returns>
    private static GpuSelection GpuWith(bool exports, bool hasModifier) => new(Gpu, GpuName, Family, Score, exports, false) { HasDrmFormatModifier = hasModifier };
}
