// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Vulkan.Tests;

/// <summary>Loads baked icons into the Vulkan backend and reads them back. A machine with no Vulkan driver skips the test.</summary>
public sealed class VulkanBakedIconTests
{
    /// <summary>Verifies that every size of each kind of icon reaches the Vulkan frame exactly as baked.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawsEveryBakedSizeExactly(CancellationToken cancellationToken)
    {
        var context = VulkanContext.TryCreate();
        Skip.When(context is null, "This machine has no Vulkan driver.");
        var side = IconBaker.DefaultSizes()[^1];
        using var gpu = new VulkanRenderBackend(context!);
        gpu.Resize(new(side, side));

        var result = await BakedIconLoadChecks.RunAsync(new(gpu, gpu.ReadPixels, () => gpu.Size), BakeTarget.Vulkan, cancellationToken);

        var report = result.Wrong.Count == 0 ? string.Empty : await CryptographyFailureReport.DescribeAsync(cancellationToken);
        await Assert.That(report).IsEqualTo(string.Empty).Because(string.Join("; ", result.Wrong));
        await Assert.That(result.SizesDrawn).IsGreaterThan(0);
    }
}
