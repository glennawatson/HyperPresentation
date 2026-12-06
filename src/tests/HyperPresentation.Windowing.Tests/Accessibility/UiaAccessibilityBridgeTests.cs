// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Attaches trees and windows to the UI Automation bridge in each order. These run only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class UiaAccessibilityBridgeTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "UI Automation only runs on Windows.";

    /// <summary>Verifies that a tree attached after the window, before it, or replacing another all work, and that the bridge never answers a request itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bridge_AttachesInEitherOrder()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var first = new ScriptedUiaTree();
        using var second = new ScriptedUiaTree();
        bool answered;
        nint result;
        bool listening;
        var bridgeAfter = new UiaAccessibilityBridge();
        using (var window = new Win32Window(RenderBackendPreference.Cpu, bridgeAfter))
        {
            bridgeAfter.Attach(first);
            bridgeAfter.Attach(second);
            answered = bridgeAfter.TryAnswerGetObject(window.WindowHandle, 0, 0, out result);
            listening = bridgeAfter.IsAssistiveTechnologyActive;
        }

        bridgeAfter.Dispose();
        bridgeAfter.Dispose();
        var bridgeBefore = new UiaAccessibilityBridge();
        bridgeBefore.Attach(first);
        using (var window = new Win32Window(RenderBackendPreference.Cpu, bridgeBefore))
        {
            window.Show();
        }

        await Assert.That(answered).IsFalse();
        await Assert.That(result).IsEqualTo(0);
        await Assert.That(listening).IsEqualTo(WindowsAccessibilityServer.IsAssistiveTechnologyListening());
        await Assert.That(() => bridgeBefore.Attach(null!)).Throws<ArgumentNullException>();
    }
}
