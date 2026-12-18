// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks a backend that shows its frames in a window that takes shared frames, on a GPU that stays alive.</summary>
public sealed class VulkanBackendDmabufFrameTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 8;

    /// <summary>Verifies a frame drawn and shown is handed to the window once, and the backend stays alive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AFrameShown_IsHandedToTheWindowOnce()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using var backend = new VulkanRenderBackend(context);
        backend.Resize(new(Side, Side));
        var window = new ScriptedDmabufWindow();
        var adopted = backend.Adopt(new(context, window, new StandInDmabufCalls(null)));

        using (var pass = backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
        }

        await Assert.That(adopted).IsTrue();
        await Assert.That(backend.IsAlive).IsTrue();
        await Assert.That(window.Shown).Count().IsEqualTo(1);
    }
}
