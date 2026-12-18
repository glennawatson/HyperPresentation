// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Icons;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Windows.Tests;

/// <summary>Loads baked icons into the Direct3D backends and reads them back.</summary>
public sealed class Direct3DBakedIconTests
{
    /// <summary>Verifies that every size of each kind of icon reaches the Direct3D 11 frame exactly as baked.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D11_DrawsEveryBakedSizeExactly(CancellationToken cancellationToken)
    {
        var side = IconBaker.DefaultSizes()[^1];
        using var gpu = new Direct3DRenderBackend();
        gpu.Resize(new(side, side));

        var result = await BakedIconLoadChecks.RunAsync(new(gpu, gpu.ReadPixels, () => gpu.Size), BakeTarget.Direct3D11, cancellationToken);

        await Assert.That(result.Wrong).IsEmpty();
        await Assert.That(result.SizesDrawn).IsGreaterThan(0);
    }

    /// <summary>Verifies that every size of each kind of icon reaches the Direct3D 12 frame exactly as baked.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D12_DrawsEveryBakedSizeExactly(CancellationToken cancellationToken)
    {
        var side = IconBaker.DefaultSizes()[^1];
        using var gpu = new Direct3D12RenderBackend();
        gpu.Resize(new(side, side));

        var result = await BakedIconLoadChecks.RunAsync(new(gpu, gpu.ReadPixels, () => gpu.Size), BakeTarget.Direct3D12, cancellationToken);

        await Assert.That(result.Wrong).IsEmpty();
        await Assert.That(result.SizesDrawn).IsGreaterThan(0);
    }
}
