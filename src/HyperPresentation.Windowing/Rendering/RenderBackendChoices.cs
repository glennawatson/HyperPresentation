// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Rendering;

/// <summary>Turns what the user chose, in the app's settings or in an environment variable, into the preference a window opens with.</summary>
public static class RenderBackendChoices
{
    /// <summary>The environment variable that picks the render backend. It wins over the app's choice.</summary>
    private const string EnvironmentVariable = "HYPERPRESENTATION_RENDER_BACKEND";

    /// <summary>The names a choice goes by, in capitals.</summary>
    private static readonly Dictionary<string, RenderBackendPreference> Names = new(StringComparer.Ordinal)
    {
        ["CPU"] = RenderBackendPreference.Cpu,
        ["PROCESSOR"] = RenderBackendPreference.Cpu,
        ["SOFTWARE"] = RenderBackendPreference.Cpu,
        ["GPU"] = RenderBackendPreference.Gpu,
        ["AUTO"] = RenderBackendPreference.Gpu,
        ["AUTOMATIC"] = RenderBackendPreference.Gpu,
        ["D3D11"] = RenderBackendPreference.Direct3D11,
        ["DIRECT3D11"] = RenderBackendPreference.Direct3D11,
        ["DX11"] = RenderBackendPreference.Direct3D11,
        ["D3D12"] = RenderBackendPreference.Direct3D12,
        ["DIRECT3D12"] = RenderBackendPreference.Direct3D12,
        ["DX12"] = RenderBackendPreference.Direct3D12,
        ["VULKAN"] = RenderBackendPreference.Vulkan,
        ["VK"] = RenderBackendPreference.Vulkan,
        ["WEBGL"] = RenderBackendPreference.WebGl,
        ["WEBGL2"] = RenderBackendPreference.WebGl,
        ["WEBGPU"] = RenderBackendPreference.WebGpu,
    };

    /// <summary>Reads the choice from the environment variable first, and uses the app's choice when the variable is not set.</summary>
    /// <param name="chosen">The preference the app's settings give.</param>
    /// <returns>The preference.</returns>
    public static RenderBackendPreference Choose(RenderBackendPreference chosen) => Parse(Environment.GetEnvironmentVariable(EnvironmentVariable)) ?? chosen;

    /// <summary>Reads a choice written as text.</summary>
    /// <param name="text">The text: <c>cpu</c>, <c>gpu</c>, <c>auto</c>, <c>d3d11</c>, <c>d3d12</c>, <c>vulkan</c>, <c>webgl</c> or <c>webgpu</c>, in any case.</param>
    /// <returns>The preference, or <see langword="null"/> when the text is empty or names none.</returns>
    public static RenderBackendPreference? Parse(string? text) =>
        text is not null && Names.TryGetValue(text.Trim().ToUpperInvariant(), out var preference) ? preference : null;
}
