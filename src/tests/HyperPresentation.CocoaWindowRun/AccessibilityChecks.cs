// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Attaches accessible trees to the window's bridge and changes them, so the bridge publishes every kind of node to AppKit.</summary>
[SupportedOSPlatform("macos")]
internal static class AccessibilityChecks
{
    /// <summary>The id of a node whose focus the keyboard moves to.</summary>
    private const int NextFocus = RunAccessibleTree.RadioId;

    /// <summary>Runs every accessibility step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window)
    {
        var bridge = (MacAccessibilityBridge)window.Accessibility;
        var worked = CheckReport.Step(report, "accessibility publish", new BridgeState(window, bridge), Publish);
        worked &= CheckReport.Step(report, "accessibility shapes", bridge, Shapes);
        worked &= CheckReport.Step(report, "accessibility voiceover", new BridgeState(window, bridge), VoiceOver);
        return worked;
    }

    /// <summary>Reads the accessibility label of the window's content view.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The label, or <see langword="null"/> when the view has none.</returns>
    private static string? LabelOf(CocoaWindow window)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var application = NativeMethods.Send(NativeMethods.GetClass("NSApplication"), Selectors.SharedApplication);
        var native = NativeMethods.Send(application, NativeMethods.Selector("windowWithWindowNumber:"), (nint)window.NativeHandle);
        var label = NativeMethods.Send(NativeMethods.Send(native, Selectors.ContentView), NativeMethods.Selector("accessibilityLabel"));
        var text = label == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.Send(label, Selectors.Utf8String));
        NativeMethods.AutoreleasePoolPop(pool);
        return text;
    }

    /// <summary>Publishes a full tree, moves the keyboard and speaks a message.</summary>
    /// <param name="state">The window and its bridge.</param>
    /// <returns><see langword="true"/> when the view took the document's name.</returns>
    private static bool Publish(BridgeState state)
    {
        using var tree = RunAccessibleTree.Full();
        state.Bridge.Attach(tree);
        tree.Changes.OnNext(new(AccessibleChangeKind.Name, RunAccessibleTree.DocumentId, null, null));

        // The same focus is not told to VoiceOver again, and a new one is.
        tree.Changes.OnNext(new(AccessibleChangeKind.Bounds, RunAccessibleTree.DocumentId, null, null));
        tree.FocusedId = NextFocus;
        tree.Changes.OnNext(new(AccessibleChangeKind.Focus, NextFocus, null, null));
        tree.Changes.OnNext(new(AccessibleChangeKind.Announcement, 0, null, null) { Message = "Run finished" });
        state.Window.PumpEvents(1);
        return LabelOf(state.Window) == RunAccessibleTree.DocumentName;
    }

    /// <summary>Attaches trees that stop short of a document, which the bridge publishes nothing for, and one whose document has no text.</summary>
    /// <param name="bridge">The bridge.</param>
    /// <returns><see langword="true"/> when the bridge took each tree and a missing tree was refused.</returns>
    private static bool Shapes(MacAccessibilityBridge bridge)
    {
        foreach (var make in new Func<RunAccessibleTree>[] { RunAccessibleTree.ApplicationOnly, RunAccessibleTree.EmptyWindow, RunAccessibleTree.Nothing, RunAccessibleTree.TextlessDocument })
        {
            using var tree = make();
            bridge.Attach(tree);
            tree.Changes.OnNext(new(AccessibleChangeKind.Name, 0, null, null));
        }

        try
        {
            bridge.Attach(null!);
        }
        catch (ArgumentNullException)
        {
            return true;
        }

        return false;
    }

    /// <summary>Lets the window follow VoiceOver, which builds the tree only when VoiceOver is on.</summary>
    /// <param name="state">The window and its bridge.</param>
    /// <returns><see langword="true"/> always; whether VoiceOver is on is up to the machine.</returns>
    private static bool VoiceOver(BridgeState state)
    {
        using var tree = RunAccessibleTree.Full();
        state.Bridge.Attach(tree);
        _ = state.Bridge.IsAssistiveTechnologyActive;
        state.Bridge.FollowVoiceOver();
        state.Window.PumpEvents(1);
        return true;
    }

    /// <summary>What the accessibility steps share.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Bridge">The window's accessibility bridge.</param>
    private sealed record BridgeState(CocoaWindow Window, MacAccessibilityBridge Bridge);
}
