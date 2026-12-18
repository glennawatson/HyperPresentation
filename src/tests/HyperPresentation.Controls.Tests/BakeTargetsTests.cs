// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the baked target of each render back end.</summary>
public sealed class BakeTargetsTests
{
    /// <summary>Verifies the baked target of each render back end, and that Linux's two back ends, Vulkan and the CPU one, read one format.</summary>
    /// <param name="kind">The back end.</param>
    /// <param name="expected">The target.</param>
    /// <param name="format">The format the target reads.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendKind.Vulkan, BakeTarget.Vulkan, BakeTarget.Vulkan)]
    [Arguments(RenderBackendKind.Cpu, BakeTarget.Cpu, BakeTarget.Vulkan)]
    [Arguments(RenderBackendKind.Direct3D11, BakeTarget.Direct3D11, BakeTarget.Vulkan)]
    [Arguments(RenderBackendKind.Direct3D12, BakeTarget.Direct3D12, BakeTarget.Direct3D12)]
    [Arguments(RenderBackendKind.Metal, BakeTarget.Metal, BakeTarget.Metal)]
    public async Task ForBackend_FindsTheTargetAndItsFormat(RenderBackendKind kind, BakeTarget expected, BakeTarget format)
    {
        await Assert.That(BakeTargets.ForBackend(kind)).IsEqualTo(expected);
        await Assert.That(BakedLayout.FormatOf(expected)).IsEqualTo(format);
    }
}
