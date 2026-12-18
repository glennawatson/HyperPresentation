// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the result of a Vulkan call becomes a handle or an exception that names the result.</summary>
public sealed class VkResultsTests
{
    /// <summary>A handle the tests pretend a call made.</summary>
    private const ulong Handle = 0x1234;

    /// <summary>A dispatchable handle the tests pretend a call made.</summary>
    private const nint DispatchableHandle = 0x5678;

    /// <summary>VK_ERROR_OUT_OF_DEVICE_MEMORY, a result a driver gives when a call fails.</summary>
    private const int OutOfDeviceMemory = -2;

    /// <summary>What the exception says.</summary>
    private const string Failure = "The GPU could not do it.";

    /// <summary>What the exception says for <see cref="OutOfDeviceMemory"/>.</summary>
    private const string FailureWithResult = "The GPU could not do it. (VK_ERROR_OUT_OF_DEVICE_MEMORY (-2))";

    /// <summary>A result the platform has no name for.</summary>
    private const int Unnamed = 424_242;

    /// <summary>Verifies a call that worked gives its handle and does not throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Success_GivesTheHandle()
    {
        await Assert.That(VkResults.Made(VkConstants.Success, Handle, Failure)).IsEqualTo(Handle);
        await Assert.That(VkResults.Made(VkConstants.Success, DispatchableHandle, Failure)).IsEqualTo(DispatchableHandle);
        await Assert.That(VkResults.MadeOrUnsupported(VkConstants.Success, DispatchableHandle, Failure)).IsEqualTo(DispatchableHandle);
        await Assert.That(static () => VkResults.Check(VkConstants.Success, Failure)).ThrowsNothing();
    }

    /// <summary>Verifies a call that failed throws with the message given and the result named.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_ThrowsWithTheResultNamed()
    {
        await Assert.That(static () => VkResults.Made(OutOfDeviceMemory, Handle, Failure)).Throws<InvalidOperationException>().WithMessage(FailureWithResult);
        await Assert.That(static () => VkResults.Made(OutOfDeviceMemory, DispatchableHandle, Failure)).Throws<InvalidOperationException>().WithMessage(FailureWithResult);
        await Assert.That(static () => VkResults.Check(OutOfDeviceMemory, Failure)).Throws<InvalidOperationException>().WithMessage(FailureWithResult);
    }

    /// <summary>Verifies a call that failed in a way that means the GPU is unusable says so with an exception the platform layer reads as a reason for another backend.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MadeOrUnsupported_Failure_ThrowsNotSupported() =>
        await Assert.That(static () => VkResults.MadeOrUnsupported(OutOfDeviceMemory, DispatchableHandle, Failure)).Throws<PlatformNotSupportedException>().WithMessage(FailureWithResult);

    /// <summary>Verifies a call that failed gives Vulkan's null handle when the caller asked for no exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MadeOrNone_GivesTheHandleOnlyOnSuccess()
    {
        await Assert.That(VkResults.MadeOrNone(VkConstants.Success, Handle)).IsEqualTo(Handle);
        await Assert.That(VkResults.MadeOrNone(OutOfDeviceMemory, Handle)).IsEqualTo(0UL);
        await Assert.That(VkResults.MadeOrNone(VkConstants.Success, DispatchableHandle)).IsEqualTo(DispatchableHandle);
        await Assert.That(VkResults.MadeOrNone(OutOfDeviceMemory, DispatchableHandle)).IsEqualTo(0);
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
        await Assert.That(() => VkResults.MadeOrDispose(OutOfDeviceMemory, Handle, freed, Failure)).Throws<InvalidOperationException>().WithMessage(FailureWithResult);
        await Assert.That(freed.IsDisposed).IsTrue();
    }

    /// <summary>Verifies a check frees what was made for a call only when the call failed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckOrDispose_FreesOnlyOnFailure()
    {
        var kept = new RecordingDisposable();
        var freed = new RecordingDisposable();

        VkResults.CheckOrDispose(VkConstants.Success, kept, Failure);

        await Assert.That(kept.IsDisposed).IsFalse();
        await Assert.That(() => VkResults.CheckOrDispose(OutOfDeviceMemory, freed, Failure)).Throws<InvalidOperationException>().WithMessage(FailureWithResult);
        await Assert.That(freed.IsDisposed).IsTrue();
    }

    /// <summary>Verifies only the result for a lost device says the device is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsDeviceLost_OnlyForALostDevice()
    {
        Gen.Int.Sample(static result => VkResults.IsDeviceLost(result) == (result == VkResultNames.DeviceLost), iter: FuzzCounts.Iterations);

        await Assert.That(VkResults.IsDeviceLost(VkResultNames.DeviceLost)).IsTrue();
        await Assert.That(VkResults.IsDeviceLost(VkConstants.Success)).IsFalse();
    }

    /// <summary>Verifies each result with a name is shown with that name and its number.</summary>
    /// <param name="result">The VkResult.</param>
    /// <param name="name">The name it is shown with.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkConstants.Success, "VK_SUCCESS")]
    [Arguments(VkResultNames.NotReady, "VK_NOT_READY")]
    [Arguments(VkResultNames.Timeout, "VK_TIMEOUT")]
    [Arguments(VkResultNames.Incomplete, "VK_INCOMPLETE")]
    [Arguments(VkResultNames.OutOfHostMemory, "VK_ERROR_OUT_OF_HOST_MEMORY")]
    [Arguments(VkResultNames.OutOfDeviceMemory, "VK_ERROR_OUT_OF_DEVICE_MEMORY")]
    [Arguments(VkResultNames.InitializationFailed, "VK_ERROR_INITIALIZATION_FAILED")]
    [Arguments(VkResultNames.DeviceLost, "VK_ERROR_DEVICE_LOST")]
    [Arguments(VkResultNames.MemoryMapFailed, "VK_ERROR_MEMORY_MAP_FAILED")]
    [Arguments(VkResultNames.ExtensionNotPresent, "VK_ERROR_EXTENSION_NOT_PRESENT")]
    [Arguments(VkResultNames.FeatureNotPresent, "VK_ERROR_FEATURE_NOT_PRESENT")]
    [Arguments(VkResultNames.IncompatibleDriver, "VK_ERROR_INCOMPATIBLE_DRIVER")]
    [Arguments(VkResultNames.TooManyObjects, "VK_ERROR_TOO_MANY_OBJECTS")]
    [Arguments(VkResultNames.FormatNotSupported, "VK_ERROR_FORMAT_NOT_SUPPORTED")]
    [Arguments(VkResultNames.FragmentedPool, "VK_ERROR_FRAGMENTED_POOL")]
    [Arguments(VkResultNames.OutOfPoolMemory, "VK_ERROR_OUT_OF_POOL_MEMORY")]
    [Arguments(VkResultNames.SurfaceLost, "VK_ERROR_SURFACE_LOST_KHR")]
    [Arguments(VkResultNames.NativeWindowInUse, "VK_ERROR_NATIVE_WINDOW_IN_USE_KHR")]
    [Arguments(VkEnums.Suboptimal, "VK_SUBOPTIMAL_KHR")]
    [Arguments(VkEnums.OutOfDate, "VK_ERROR_OUT_OF_DATE_KHR")]
    public async Task Describe_NamesEveryKnownResult(int result, string name) =>
        await Assert.That(VkResultNames.Describe(result)).IsEqualTo(string.Create(CultureInfo.InvariantCulture, $"{name} ({result})"));

    /// <summary>Verifies a result with no name is shown with its number only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_UnnamedResult_ShowsTheNumber() =>
        await Assert.That(VkResultNames.Describe(Unnamed)).IsEqualTo("VkResult 424242");

    /// <summary>Verifies any failure text keeps what failed and ends with the result, whatever the result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Describe_AnyResult_KeepsTheFailureAndShowsTheResult()
    {
        Gen.Int.Sample(
            static result =>
            {
                var text = VkResults.Describe(Failure, result);
                return text.StartsWith(Failure, StringComparison.Ordinal) && text.Contains(result.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(VkResults.Describe(Failure, OutOfDeviceMemory)).IsEqualTo(FailureWithResult);
    }
}
