// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Hands the calls that take a resize or a fence result any result there is: a removed device is recorded and stays recorded, any
/// other failure throws, and a success loses nothing. Skips off Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DResultFuzzTests
{
    /// <summary>The side of a frame.</summary>
    private const int Side = 4;

    /// <summary>The most results handed to one device.</summary>
    private const int MostResults = 6;

    /// <summary>How many devices a property makes.</summary>
    private const int Devices = 100;

    /// <summary>The DXGI result for a hung device.</summary>
    private const int DeviceHung = unchecked((int)0x887A0006);

    /// <summary>The DXGI result for a removed device.</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>The DXGI result for a reset device.</summary>
    private const int DeviceReset = unchecked((int)0x887A0007);

    /// <summary>The DXGI result for a driver that failed.</summary>
    private const int DriverInternalError = unchecked((int)0x887A0020);

    /// <summary>The DXGI status for a window nothing shows, which is a success.</summary>
    private const int Occluded = 0x087A0001;

    /// <summary>The DXGI result for a call made wrongly.</summary>
    private const int InvalidCall = unchecked((int)0x887A0001);

    /// <summary>Gets sequences of results, the ones DXGI gives mixed with any number.</summary>
    private static Gen<int[]> Results =>
        Gen.Select(Gen.Bool, Gen.Int, Gen.Int[0, Known.Length - 1], static (any, number, index) => any ? number : Known[index]).Array[1, MostResults];

    /// <summary>Gets the results DXGI gives.</summary>
    private static ReadOnlySpan<int> Known => [DeviceHung, DeviceRemoved, DeviceReset, DriverInternalError, 0, Occluded, InvalidCall];

    /// <summary>Verifies any result of resizing a Direct3D 11 window's buffers is kept, recorded as a lost device or thrown.</summary>
    [Test]
    public void BindWindowBuffer_AnyResults_KeepsLosesOrThrows() =>
        Results.Sample(
            static results =>
            {
                using var device = new Direct3DDevice(0);
                device.Resize(Side, Side);
                return Follows(results, device.BindWindowBuffer, () => device.IsLost);
            },
            iter: Devices,
            threads: 1);

    /// <summary>Verifies any result of resizing a Direct3D 12 window's buffers is kept, recorded as a lost device or thrown.</summary>
    [Test]
    public void BindWindowBuffers_AnyResults_KeepsLosesOrThrows() =>
        Results.Sample(
            static results =>
            {
                using var device = new Direct3D12Device(0);
                device.Resize(Side, Side);
                return Follows(results, device.BindWindowBuffers, () => device.IsLost);
            },
            iter: Devices,
            threads: 1);

    /// <summary>
    /// Verifies any result of signalling a fence is followed. A failure names a value the fence never reaches, which must not be waited
    /// for; a success names the value the resize already waited for.
    /// </summary>
    [Test]
    public void WaitForFence_AnyResults_KeepsLosesOrThrows() =>
        Gen.Select(Results, Gen.ULong).Sample(
            static (results, never) =>
            {
                using var device = new Direct3D12Device(0);
                device.Resize(Side, Side);
                return Follows(results, result => device.WaitForFence(result, result < 0 ? never : 0), () => device.IsLost);
            },
            iter: Devices,
            threads: 1);

    /// <summary>
    /// Verifies any failure to ask for the fence's event is recorded as a lost device or thrown, without waiting for an event nothing
    /// will set. The successful wait is the one every frame makes.
    /// </summary>
    [Test]
    public void AwaitFenceEvent_AnyFailures_LosesOrThrows() =>
        Results.Sample(
            static results =>
            {
                using var device = new Direct3D12Device(0);
                return Follows(Array.FindAll(results, static result => result < 0), device.AwaitFenceEvent, () => device.IsLost);
            },
            iter: Devices,
            threads: 1);

    /// <summary>Hands each result to a call and checks what it did against what the result means.</summary>
    /// <param name="results">The results, in order.</param>
    /// <param name="call">The call that takes a result.</param>
    /// <param name="isLost">Reads whether the device was recorded as lost.</param>
    /// <returns><see langword="true"/> when every result did what it means.</returns>
    private static bool Follows(int[] results, Action<int> call, Func<bool> isLost)
    {
        var lost = false;
        foreach (var result in results)
        {
            var removes = result is DeviceHung or DeviceRemoved or DeviceReset or DriverInternalError;
            var threw = false;
            try
            {
                call(result);
            }
            catch (Exception exception) when (exception is InvalidOperationException or System.Runtime.InteropServices.COMException)
            {
                threw = true;
            }

            lost |= removes;
            if (threw != (result < 0 && !removes) || isLost() != lost)
            {
                return false;
            }
        }

        return true;
    }
}
