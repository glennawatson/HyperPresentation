// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The windowing library's public API as the test generator writes it: a call of every member, and what is left to other tests.</summary>
[FuzzPublicApi(typeof(WindowEvent))]
[FuzzBuildFrom(typeof(LayoutRect))]
[FuzzValuesFrom(typeof(WindowingValues))]
[FuzzValuesFrom(typeof(ImagePathValues))]
[FuzzedElsewhere(typeof(BackendChoice), "The data RenderBackendSelector returns, with no code of its own; RenderBackendSelectorTests checks every choice it holds.")]
[FuzzExplained("RenderBackendSelector.Choose", "Generic over the state its factories take; RenderBackendSelectorTests and RenderBackendSelectorFallbackTests cover every fallback.")]
[FuzzExplained("DisposeOnFailure.Make", $"Generic over what it owns and makes. {DisposeTest}")]
[FuzzExplained("DisposeOnFailure.Run", $"Generic over what it owns. {DisposeTest}")]
[FuzzedElsewhere(typeof(AccessibleWindow), "Opens a native window and its screen reader bridge; AccessibleWindowTests covers it, and the platform tests drive real windows.")]
[FuzzedElsewhere(typeof(QuadBatcher<>), $"Generic over its tile type. {BatchTest}")]
[FuzzedElsewhere(typeof(QuadBatch<>), $"One run of a QuadBatcher. {BatchTest}")]
internal static partial class WindowingApi
{
    /// <summary>Why the disposal helpers are left to their own test.</summary>
    private const string DisposeTest = "DisposeOnFailureTests checks any value and any succeeding or failing step against a model.";

    /// <summary>Why the quad batches are left to their own test.</summary>
    private const string BatchTest = "QuadBatcherFuzzTests checks any run of clips, opacities, clears and quads against a model.";
}
