// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the render backend selector's guards, and that a GPU backend that started but is not alive is released before the CPU is used.</summary>
public sealed class RenderBackendSelectorFallbackTests
{
    /// <summary>Verifies that a missing factory is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_RefusesMissingFactories()
    {
        await Assert.That(static () => RenderBackendSelector.Choose(RenderBackendPreference.Gpu, 0, null!, static _ => NewCpu())).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderBackendSelector.Choose(RenderBackendPreference.Gpu, 0, static _ => null, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a GPU backend that is not alive is disposed and the CPU backend takes its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ADeadGpuBackend_IsReleasedAndTheCpuIsUsed()
    {
        var dead = NewCpu();
        dead.Dispose();

        var choice = RenderBackendSelector.Choose(RenderBackendPreference.Gpu, dead, static backend => backend, static _ => NewCpu());

        await Assert.That(dead.IsAlive).IsFalse();
        await Assert.That(choice.FellBack).IsTrue();
        await Assert.That(choice.Backend).IsNotSameReferenceAs(dead);
        choice.Backend.Dispose();
    }

    /// <summary>Makes a CPU backend that shows nothing.</summary>
    /// <returns>The backend.</returns>
    private static CpuRenderBackend NewCpu() => new(static (_, _, _) => { });
}
