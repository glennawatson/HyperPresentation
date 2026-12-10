// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Vulkan call's result becomes a handle or an exception.</summary>
public sealed class VkResultsTests
{
    /// <summary>A handle the tests pretend a call made.</summary>
    private const ulong Handle = 0x1234;

    /// <summary>VK_ERROR_OUT_OF_DEVICE_MEMORY, a result a driver gives when a call fails.</summary>
    private const int OutOfDeviceMemory = -2;

    /// <summary>What the exception says.</summary>
    private const string Failure = "The GPU could not do it.";

    /// <summary>Verifies a call that worked gives its handle and does not throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Success_GivesTheHandle()
    {
        await Assert.That(VkResults.Made(VkConstants.Success, Handle, Failure)).IsEqualTo(Handle);
        await Assert.That(static () => VkResults.Check(VkConstants.Success, Failure)).ThrowsNothing();
    }

    /// <summary>Verifies a call that failed throws with the message given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_Throws()
    {
        await Assert.That(static () => VkResults.Made(OutOfDeviceMemory, Handle, Failure)).Throws<InvalidOperationException>().WithMessage(Failure);
        await Assert.That(static () => VkResults.Check(OutOfDeviceMemory, Failure)).Throws<InvalidOperationException>().WithMessage(Failure);
    }

    /// <summary>Verifies what was made for a call is freed only when the call failed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MadeOrDispose_FreesOnlyOnFailure()
    {
        var kept = new RecordingDisposable();
        var freed = new RecordingDisposable();

        var handle = VkResults.MadeOrDispose(VkConstants.Success, Handle, kept, Failure);

        await Assert.That(handle).IsEqualTo(Handle);
        await Assert.That(kept.IsDisposed).IsFalse();
        await Assert.That(() => VkResults.MadeOrDispose(OutOfDeviceMemory, Handle, freed, Failure)).Throws<InvalidOperationException>().WithMessage(Failure);
        await Assert.That(freed.IsDisposed).IsTrue();
    }
}
