// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Shows why the public types of the platform and GPU libraries are not fuzzed with generated calls. Each one opens a native window, a
/// GPU device, a system dialog or a screen reader connection, so a generated call would open real windows and dialogs on the machine
/// running the tests, or fail for want of a display or GPU rather than for its input. Each reason names the tests that drive the type
/// against real or faked native services instead; the input those services send back is fuzzed through the parsers that read it.
/// </summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Why a type that opens a native window is not fuzzed.</summary>
    private const string OpensWindows = "Opens native windows on the machine running the tests";

    /// <summary>Why a GPU backend is not fuzzed.</summary>
    private const string NeedsGpu = "Renders through a GPU device, which most test machines lack";

    /// <summary>Gets the reason each public type is not fuzzed, by library.</summary>
    private static Dictionary<Assembly, Dictionary<Type, string>> Reasons { get; } = new()
    {
        [typeof(LinuxPlatform).Assembly] = new()
        {
            [typeof(LinuxAccessibility)] = "Connects to the session's AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.",
            [typeof(AtSpiAccessibilityBridge)] = "Publishes a tree on the AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.",
            [typeof(LinuxPlatform)] = $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.",
            [typeof(LinuxWindows)] = $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.",
            [typeof(WaylandWindow)] = $"{OpensWindows}; the WaylandWindow tests drive it against FakeWaylandCompositor, and NativeInputFuzzTests reads any messages and key maps it sends.",
            [typeof(X11Window)] = $"{OpensWindows}; the X11Window tests drive it against a private X server, and X11InputTests sends it each kind of input.",
        },
        [typeof(WindowsPlatform).Assembly] = new()
        {
            [typeof(UiaAccessibilityBridge)] = "Answers UI Automation clients on Windows only; WindowsPlatformTests and UiaClient query it on Windows runners.",
            [typeof(WindowsAccessibilityServer)] = "Hosts UI Automation providers for a Win32 window on Windows only; WindowsPlatformTests drives it on Windows runners.",
            [typeof(CommonItemDialog)] = "Shows the Windows file dialog, which waits for a person; Win32DialogTests drives it with Win32DialogDriver on Windows runners.",
            [typeof(Win32Window)] = $"{OpensWindows}; the Win32Window tests drive it on Windows runners, and Win32MessageReaderFuzzTests reads any messages.",
            [typeof(WindowsPlatform)] = $"{OpensWindows}; WindowsPlatformTests opens them on Windows runners.",
        },
        [typeof(MacOSPlatform).Assembly] = new()
        {
            [typeof(CocoaWindow)] = $"{OpensWindows}; the Cocoa tests drive it through CocoaWindowRun on macOS runners.",
            [typeof(MacAccessibilityBridge)] = "Answers the macOS accessibility API on macOS only; MacAccessibilityBridgeTests drives it on macOS runners.",
            [typeof(MacOSPlatform)] = $"{OpensWindows}; the Cocoa tests open them on macOS runners.",
        },
        [typeof(VulkanRenderBackend).Assembly] = new()
        {
            [typeof(DmabufFrame)] = "Data handed between a Wayland window and the Vulkan backend, with no code of its own; VulkanDmabufChainTests passes real frames.",
            [typeof(VulkanContext)] = $"{NeedsGpu}; VulkanContextTests opens it where a Vulkan driver exists, including a software one.",
            [typeof(VulkanRenderBackend)] = $"{NeedsGpu}; VulkanRenderBackendTests checks every draw against the CPU backend through GpuBackendChecks.",
        },
        [typeof(Direct3DRenderBackend).Assembly] = new() { [typeof(Direct3DRenderBackend)] = $"{NeedsGpu} on Windows; Direct3DRenderBackendTests checks its draws against the CPU backend." },
        [typeof(Direct3D12RenderBackend).Assembly] = new() { [typeof(Direct3D12RenderBackend)] = $"{NeedsGpu} on Windows; Direct3D12RenderBackendTests checks its draws against the CPU backend." },
        [typeof(MetalRenderBackend).Assembly] = new() { [typeof(MetalRenderBackend)] = $"{NeedsGpu} on macOS; MetalRenderBackendTests checks its draws against the CPU backend." },
    };

    /// <summary>Verifies that every public type of the platform and GPU libraries has a reason, and every reason a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryNativeType_HasAReason()
    {
        using (Assert.Multiple())
        {
            foreach (var (library, reasons) in Reasons)
            {
                await Assert.That(NativeApiLedger.Unlisted(library, reasons)).IsEmpty();
                await Assert.That(NativeApiLedger.Stale(library, reasons)).IsEmpty();
            }
        }
    }
}
