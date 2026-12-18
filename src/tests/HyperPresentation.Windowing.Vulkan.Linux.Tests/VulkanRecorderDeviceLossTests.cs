// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the frame recorder, frame resources, pass, tiles and surface factory over any operations, disposed tiles and lost devices.
/// </summary>
public sealed class VulkanRecorderDeviceLossTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of a frame or tile.</summary>
    private const int MostSide = 32;

    /// <summary>The most operations of a frame.</summary>
    private const int MostOps = 12;

    /// <summary>The copies and presents of a frame shown twice.</summary>
    private const int ShownTwice = 2;

    /// <summary>The tiles a frame may draw.</summary>
    private const int Tiles = 3;

    /// <summary>The most bytes a staging buffer is asked for, past its smallest size.</summary>
    private const int MostStaging = 1 << 21;

    /// <summary>Verifies that a backend whose device goes while a window takes the frame stops being alive and keeps no frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ADeviceLostWhileShowing_KeepsNoFrame()
    {
        if (VulkanContext.TryCreate() is null)
        {
            Skip.Test(NoDriver);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Bool).Sample(
            (width, height, refusedFirst) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var context = VulkanContext.TryCreate()!;
                using var backend = new VulkanRenderBackend(context);
                backend.Resize(new(width, height));
                var window = new ScriptedDmabufWindow { Accepts = !refusedFirst };
                var nothing = backend.Adopt(null);
                var adopted = backend.Adopt(new(context, window, new StandInDmabufCalls(null)));
                window.Accepts = true;
                var again = backend.Adopt(new(context, window, new StandInDmabufCalls(null)));
                var replaced = backend.Adopt(new(context, window, new StandInDmabufCalls(null)));
                window.Taking = () => context.NoteResult(VkResultNames.DeviceLost);
                using (var pass = backend.BeginFrame())
                {
                    pass.Clear(uint.MaxValue);
                }

                return !nothing && adopted != refusedFirst && again && replaced && !backend.IsAlive && backend.KeptFrames == 0 && window.Shown.Count == 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
