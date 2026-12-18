// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Vulkan.Tests;

/// <summary>Checks that a Linux Vulkan backend refuses to present to a Win32 window.</summary>
public sealed class VulkanWin32PresentTests
{
    /// <summary>Verifies that any window handle is not presented to, whether the call answers or says the driver cannot make it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWin32Window_IsNotPresentedTo()
    {
        var context = VulkanContext.TryCreate();
        if (context is null)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using var backend = new VulkanRenderBackend(context);
        var checkedCases = 0;
        Gen.Int.Sample(
            window =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    return !backend.TryPresentToWin32Window(0, window);
                }
                catch (Exception error) when (error is InvalidOperationException or PlatformNotSupportedException or EntryPointNotFoundException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
