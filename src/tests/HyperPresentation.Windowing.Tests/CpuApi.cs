// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// The CPU rendering library's public API as the test generator writes it: a call of every member, each drawing into a small backend
/// of its own, and what is left to other tests.
/// </summary>
[FuzzPublicApi(typeof(CpuFill))]
[FuzzBuildFrom(typeof(WindowEvent))]
[FuzzBuildFrom(typeof(LayoutRect))]
[FuzzScope(typeof(CpuScope))]
[FuzzedElsewhere(typeof(CpuPixelSurface), $"Owns pixel memory. {BackendTest}")]
[FuzzedElsewhere(typeof(CpuRenderBackend), $"Owns its frame's pixels. {BackendTest}")]
[FuzzedElsewhere(typeof(CpuFramePass), $"Owns the frame's draws until it presents them. {BackendTest}")]
[FuzzedElsewhere(typeof(ScaledCopyCache), "Owns pooled scalings; ScaledCopyCacheFuzzTests draws, writes and lets go of surfaces through it into frames of any shape.")]
internal static partial class CpuApi
{
    /// <summary>Why the backend and its surfaces are left to their own test.</summary>
    private const string BackendTest = "CpuRenderBackendFuzzTests makes, writes, resizes and draws surfaces and frames of any size through the backend against a model.";

    /// <summary>The largest side of a surface made for a call.</summary>
    private const int SurfaceSide = 48;

    /// <summary>Gets the call's backend.</summary>
    private static Gen<Func<CpuScope, CpuRenderBackend>> Backends { get; } = Gen.Const<Func<CpuScope, CpuRenderBackend>>(static scope => scope.Backend);

    /// <summary>Gets surfaces of any size made for the call.</summary>
    private static Gen<Func<CpuScope, CpuPixelSurface>> Surfaces { get; } = Gen.Select(
        Gen.Int[1, SurfaceSide],
        Gen.Int[1, SurfaceSide],
        static (width, height) => (Func<CpuScope, CpuPixelSurface>)(scope => scope.Surface(width, height)));
}
