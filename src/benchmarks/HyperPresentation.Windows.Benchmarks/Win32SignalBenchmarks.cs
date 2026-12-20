// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures a window's answers to the messages Windows sends about its size and the system.</summary>
public class Win32SignalBenchmarks
{
    /// <summary>The WM_SIZE message, sent for each step of a resize.</summary>
    private const uint Size = 0x0005;

    /// <summary>The WM_SETTINGCHANGE message.</summary>
    private const uint SettingChange = 0x001A;

    /// <summary>The WM_POWERBROADCAST message.</summary>
    private const uint PowerBroadcast = 0x0218;

    /// <summary>The PBT_APMRESUMEAUTOMATIC event.</summary>
    private const nuint Resume = 0x12;

    /// <summary>The window.</summary>
    private Win32Window _window = null!;

    /// <summary>The window's handle.</summary>
    private nint _handle;

    /// <summary>The events and notices heard.</summary>
    private int _heard;

    /// <summary>Opens a window and follows its events and its system.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _window = new(RenderBackendPreference.Cpu, new NoAccessibility());
        _ = _window.Resized.SubscribeSafe(_ => _heard++);
        _ = _window.SystemMonitor.Resumed.SubscribeSafe(_ => _heard++);
        _handle = (nint)_window.NativeHandle;
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => _window.Dispose();

    /// <summary>The size message of a resize step.</summary>
    /// <returns>The window's answer.</returns>
    [Benchmark]
    public nint Resized() => Win32WindowClass.WindowProcedure(_handle, Size, 0, 0);

    /// <summary>A setting changes that is not one of the preferences.</summary>
    /// <returns>The window's answer.</returns>
    [Benchmark]
    public nint UnchangedSettings() => Win32WindowClass.WindowProcedure(_handle, SettingChange, 0, 0);

    /// <summary>The system wakes.</summary>
    /// <returns>The window's answer.</returns>
    [Benchmark]
    public nint Resumed() => Win32WindowClass.WindowProcedure(_handle, PowerBroadcast, Resume, 0);

    /// <summary>A bridge for a window no screen reader asks about.</summary>
    private sealed class NoAccessibility : IAccessibilityBridge
    {
        /// <inheritdoc />
        public bool IsAssistiveTechnologyActive => false;

        /// <inheritdoc />
        public void Attach(IAccessibleTree tree)
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}
