// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Testing;
using Direct3D11Formats = HyperPresentation.Rendering.Direct3D.Interop.DxgiFormats;
using Direct3D11Results = HyperPresentation.Rendering.Direct3D.Interop.HResult;
using Direct3D12Formats = HyperPresentation.Rendering.Direct3D12.Interop.DxgiFormats;
using Direct3D12Results = HyperPresentation.Rendering.Direct3D12.Interop.HResult;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks which results of presenting a frame mean the GPU device is gone for good, and the DXGI format numbers the backends pass. These
/// touch no GPU, so they run on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DxgiPresentResultTests
{
    /// <summary>The DXGI result for a device that hung (DXGI_ERROR_DEVICE_HUNG).</summary>
    private const int DeviceHung = unchecked((int)0x887A0006);

    /// <summary>The DXGI result for a device that was removed (DXGI_ERROR_DEVICE_REMOVED).</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>The DXGI result for a device that was reset (DXGI_ERROR_DEVICE_RESET).</summary>
    private const int DeviceReset = unchecked((int)0x887A0007);

    /// <summary>The DXGI result for a driver that failed inside (DXGI_ERROR_DRIVER_INTERNAL_ERROR).</summary>
    private const int DriverInternalError = unchecked((int)0x887A0020);

    /// <summary>The action the failed check reports in its message.</summary>
    private const string Action = "serialise it";

    /// <summary>DXGI_STATUS_OCCLUDED, a success code that says the window is hidden.</summary>
    private const int Occluded = 0x087A0001;

    /// <summary>DXGI_ERROR_INVALID_CALL, which a bad call gets and which leaves the device usable.</summary>
    private const int InvalidCall = unchecked((int)0x887A0001);

    /// <summary>The DXGI number of 8 bit BGRA (DXGI_FORMAT_B8G8R8A8_UNORM).</summary>
    private const uint Bgra = 87;

    /// <summary>The DXGI number of two 32 bit floats (DXGI_FORMAT_R32G32_FLOAT).</summary>
    private const uint Float2 = 16;

    /// <summary>The DXGI number of four 8 bit unsigned values (DXGI_FORMAT_R8G8B8A8_UNORM).</summary>
    private const uint Bytes4 = 28;

    /// <summary>Verifies that the four DXGI results that end a device are lost devices for both backends, and that success, an occluded window and a bad call are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsDeviceLost_NamesTheFourResultsThatEndADevice()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Direct3D11Results.IsDeviceLost(DeviceHung)).IsTrue();
            await Assert.That(Direct3D11Results.IsDeviceLost(DeviceRemoved)).IsTrue();
            await Assert.That(Direct3D11Results.IsDeviceLost(DeviceReset)).IsTrue();
            await Assert.That(Direct3D11Results.IsDeviceLost(DriverInternalError)).IsTrue();
            await Assert.That(Direct3D11Results.IsDeviceLost(0)).IsFalse();
            await Assert.That(Direct3D11Results.IsDeviceLost(Occluded)).IsFalse();
            await Assert.That(Direct3D11Results.IsDeviceLost(InvalidCall)).IsFalse();
            await Assert.That(Direct3D12Results.IsDeviceLost(DeviceHung)).IsTrue();
            await Assert.That(Direct3D12Results.IsDeviceLost(DeviceRemoved)).IsTrue();
            await Assert.That(Direct3D12Results.IsDeviceLost(DeviceReset)).IsTrue();
            await Assert.That(Direct3D12Results.IsDeviceLost(DriverInternalError)).IsTrue();
            await Assert.That(Direct3D12Results.IsDeviceLost(0)).IsFalse();
            await Assert.That(Direct3D12Results.IsDeviceLost(Occluded)).IsFalse();
            await Assert.That(Direct3D12Results.IsDeviceLost(InvalidCall)).IsFalse();
        }
    }

    /// <summary>Verifies that for any result both backends agree on whether the device is lost, and that a lost device is always a failure code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsDeviceLost_AnyResult_BothBackendsAgreeAndLossIsAFailure()
    {
        var checkedCases = 0;
        Gen.Int.Sample(
            result =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var lost = Direct3D11Results.IsDeviceLost(result);
                return lost == Direct3D12Results.IsDeviceLost(result) && (!lost || result < 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the message of a failed Direct3D 12 check carries the text the call gave, and only when it gave one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D12Check_FailureWithDetail_CarriesTheDetail()
    {
        const int failure = unchecked((int)0x80070057);

        var withDetail = Throw(static () => Direct3D12Results.Check(failure, Action, "The version is unknown."));
        var withoutDetail = Throw(static () => Direct3D12Results.Check(failure, Action, string.Empty));
        var plain = Throw(static () => Direct3D12Results.Check(failure, Action));

        using (Assert.Multiple())
        {
            await Assert.That(withDetail).Contains("could not serialise it").And.Contains("0x80070057").And.EndsWith("The version is unknown.");
            await Assert.That(withoutDetail).EndsWith("(HRESULT 0x80070057).");
            await Assert.That(plain).IsEqualTo(withoutDetail);
            await Assert.That(static () => Direct3D12Results.Check(0, Action, "ignored")).ThrowsNothing();
        }
    }

    /// <summary>Verifies that a format number a backend passes to DXGI is the number DXGI gives that format.</summary>
    /// <param name="actual">The constant the backend uses.</param>
    /// <param name="expected">The number in the DXGI_FORMAT enumeration.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Direct3D11Formats.Bgra, Bgra)]
    [Arguments(Direct3D12Formats.Bgra, Bgra)]
    [Arguments(Direct3D11Formats.Float2, Float2)]
    [Arguments(Direct3D12Formats.Float2, Float2)]
    [Arguments(Direct3D11Formats.Bytes4, Bytes4)]
    [Arguments(Direct3D12Formats.Bytes4, Bytes4)]
    public async Task Formats_AreTheDxgiNumbers(uint actual, uint expected) =>
        await Assert.That(actual).IsEqualTo(expected);

    /// <summary>Runs an action and gives the message of the exception it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The message.</returns>
    private static string Throw(Action action)
    {
        try
        {
            action();
            return string.Empty;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
    }
}
