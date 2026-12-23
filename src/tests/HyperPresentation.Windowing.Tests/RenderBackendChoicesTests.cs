// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a choice written as text becomes the preference a window opens with.</summary>
public sealed class RenderBackendChoicesTests
{
    /// <summary>Text names are read in any case, and the short names work too.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TextNamesAreReadInAnyCase()
    {
        await Assert.That(RenderBackendChoices.Parse("d3d12")).IsEqualTo(RenderBackendPreference.Direct3D12);
        await Assert.That(RenderBackendChoices.Parse(" DX11 ")).IsEqualTo(RenderBackendPreference.Direct3D11);
        await Assert.That(RenderBackendChoices.Parse("Vulkan")).IsEqualTo(RenderBackendPreference.Vulkan);
        await Assert.That(RenderBackendChoices.Parse("WebGL")).IsEqualTo(RenderBackendPreference.WebGl);
        await Assert.That(RenderBackendChoices.Parse("webgl2")).IsEqualTo(RenderBackendPreference.WebGl);
        await Assert.That(RenderBackendChoices.Parse("WebGPU")).IsEqualTo(RenderBackendPreference.WebGpu);
        await Assert.That(RenderBackendChoices.Parse("cpu")).IsEqualTo(RenderBackendPreference.Cpu);
        await Assert.That(RenderBackendChoices.Parse("auto")).IsEqualTo(RenderBackendPreference.Gpu);
    }

    /// <summary>Empty or unknown text names no choice, so the app's choice stands.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UnknownTextNamesNoChoice()
    {
        await Assert.That(RenderBackendChoices.Parse(null)).IsNull();
        await Assert.That(RenderBackendChoices.Parse(string.Empty)).IsNull();
        await Assert.That(RenderBackendChoices.Parse("metal3000")).IsNull();
    }
}
