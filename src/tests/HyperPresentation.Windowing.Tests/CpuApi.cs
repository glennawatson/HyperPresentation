// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The CPU rendering library's public API as the test generator writes it: a call of every member, and what is left to other tests.</summary>
[FuzzPublicApi(typeof(CpuFill))]
[FuzzBuildFrom(typeof(WindowEvent))]
[FuzzBuildFrom(typeof(LayoutRect))]
[FuzzedElsewhere(typeof(CpuPixelSurface), $"Owns pixel memory. {BackendTest}")]
[FuzzedElsewhere(typeof(CpuRenderBackend), $"Owns its frame's pixels. {BackendTest}")]
internal static partial class CpuApi
{
    /// <summary>Why the backend and its surfaces are left to their own test.</summary>
    private const string BackendTest = "CpuRenderBackendFuzzTests makes, writes, resizes and draws surfaces and frames of any size through the backend against a model.";
}
