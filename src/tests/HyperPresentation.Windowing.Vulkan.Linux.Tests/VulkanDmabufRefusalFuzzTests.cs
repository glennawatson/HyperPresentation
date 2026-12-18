// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests;

namespace HyperPresentation.Windowing.Vulkan.Tests;

/// <summary>Checks the chain that shares frames as dmabufs when a GPU refuses a step.</summary>
public sealed class VulkanDmabufRefusalFuzzTests
{
    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 64;

    /// <summary>The names of the steps a GPU can refuse.</summary>
    private static readonly RefusedStep[] Refusals = [RefusedStep.CreateImage, RefusedStep.Allocate, RefusedStep.BindImageMemory, RefusedStep.GetMemoryFd];

    /// <summary>Verifies a chain whose GPU refuses a step is left unusable, and any use of it after does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRefusedStep_LeavesAChainUnusable()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is not { CanExportDmabuf: true }, "This GPU cannot share frames as dmabufs.");
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Refusals), Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (refused, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var context = VulkanContext.TryCreate()!;
                var window = new ScriptedDmabufWindow();
                using var backend = new VulkanRenderBackend(context);
                backend.Resize(new(width, height));
                VulkanDmabufChain chain = new(context, window, DmabufStandIns.Refusing(context, refused));
                var adopted = backend.Adopt(chain);
                var shares = VulkanDmabufChain.Shares(context, DmabufStandIns.Refusing(context, refused));
                using var pipelines = new VulkanPipelines(context);
                using var frame = new VulkanFrameTarget(context, pipelines.RenderPass, width, height);
                using var unusable = new VulkanDmabufChain(context, window, DmabufStandIns.Refusing(context, refused));
                unusable.RecordCopy(default, frame);
                unusable.Present();
                using var sized = VulkanDmabufChain.TryCreate(context, window, canExport: true)!;
                sized.RecordCopy(default, frame);
                sized.Resize(width + 1, height);
                sized.RecordCopy(default, frame);
                sized.Present();
                shares |= VulkanDmabufChain.SharesWhenOffered(context, offered: false) || VulkanDmabufChain.SharesThrough(context, default);
                return !adopted && !shares && VulkanDmabufChain.Shares(context) && VulkanDmabufChain.WithGetMemoryFd(context, window, default) is null
                    && !backend.Adopt(VulkanDmabufChain.TryCreate(context, window, canExport: false));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
