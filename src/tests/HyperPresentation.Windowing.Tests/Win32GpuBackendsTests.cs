// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Starts the graphics backend of a real window for each preference, and for a window that does not exist, which no backend can draw to. These run only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Win32GpuBackendsTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Direct3D only runs on Windows.";

    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop for a swap chain to present to.";

    /// <summary>A window handle that no window has.</summary>
    private const nint NoSuchWindow = 0xDEAD;

    /// <summary>Verifies that every preference gives a backend for a real window.</summary>
    /// <param name="preference">The preference.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Direct3D11)]
    [Arguments(RenderBackendPreference.Direct3D12)]
    [Arguments(RenderBackendPreference.Vulkan)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task EachPreference_GivesABackendForARealWindow(RenderBackendPreference preference)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var backend = Win32GpuBackends.Start(preference, (nint)window.WindowHandle);

        await Assert.That(backend).IsNotNull();
    }

    /// <summary>Verifies that a window that does not exist gives no backend, whichever the preference, so the caller falls back to the processor.</summary>
    /// <param name="preference">The preference.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RenderBackendPreference.Direct3D11)]
    [Arguments(RenderBackendPreference.Direct3D12)]
    [Arguments(RenderBackendPreference.Vulkan)]
    [Arguments(RenderBackendPreference.Gpu)]
    public async Task NoSuchWindow_GivesNoBackend(RenderBackendPreference preference)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var backend = Win32GpuBackends.Start(preference, NoSuchWindow);

        await Assert.That(backend).IsNull();
    }

    /// <summary>Verifies that only failures meaning the machine has no Direct3D 12 let the next backend take its turn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeansNoDirect3D12_OnlyForAMissingDevice()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Win32GpuBackends.MeansNoDirect3D12(new InvalidOperationException())).IsTrue();
            await Assert.That(Win32GpuBackends.MeansNoDirect3D12(new DllNotFoundException())).IsTrue();
            await Assert.That(Win32GpuBackends.MeansNoDirect3D12(new EntryPointNotFoundException())).IsTrue();
            await Assert.That(Win32GpuBackends.MeansNoDirect3D12(new ArgumentException("A bad argument."))).IsFalse();
        }
    }

    /// <summary>Verifies that a machine with no Vulkan driver gets no Vulkan backend. This touches no driver, so it runs everywhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Vulkan_WithoutADriver_GivesNothing() =>
        await Assert.That(Win32GpuBackends.Vulkan(null, NoSuchWindow)).IsNull();

    /// <summary>
    /// Verifies that something usable is kept and left alone, that something unusable is disposed and not handed back, and that
    /// nothing at all is refused. A plain disposable stands in for a backend, so this runs everywhere.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeptIf_KeepsTheUsableAndDisposesTheRest()
    {
        var usable = new RecordingDisposable();
        var unusable = new RecordingDisposable();

        var kept = Win32GpuBackends.KeptIf(usable, usable: true);
        var dropped = Win32GpuBackends.KeptIf(unusable, usable: false);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsSameReferenceAs(usable);
            await Assert.That(usable.IsDisposed).IsFalse();
            await Assert.That(dropped).IsNull();
            await Assert.That(unusable.IsDisposed).IsTrue();
            await Assert.That(static () => Win32GpuBackends.KeptIf<RecordingDisposable>(null!, usable: true)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>
    /// Verifies that something is used, with the rest of its arguments, only when it was made, and that the use's answer comes back.
    /// Plain values stand in for a GPU context, so this runs everywhere.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WhenMade_UsesOnlyWhatWasMade()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String.Null(), Gen.Int).Sample(
            (made, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var uses = 0;
                var answer = Win32GpuBackends.WhenMade(
                    made,
                    state,
                    (value, extra) =>
                    {
                        uses++;
                        return $"{value}:{extra}";
                    });
                return made is null
                    ? answer is null && uses == 0
                    : answer == $"{made}:{state}" && uses == 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
