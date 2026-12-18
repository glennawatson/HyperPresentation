// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Attaches accessible trees to the window's bridge and changes them, so the bridge publishes every kind of node to AppKit.</summary>
internal static class AccessibilityChecks
{
    /// <summary>The number of the last line of the field of three lines, counting from 0.</summary>
    private const long LastLine = 2;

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
        worked &= CheckReport.Step(report, "accessibility actions", new BridgeState(window, bridge), Actions);
        worked &= CheckReport.Step(report, "accessibility text", new BridgeState(window, bridge), Text);
        worked &= CheckReport.Step(report, "accessibility shapes", bridge, Shapes);
        worked &= CheckReport.Step(report, "accessibility voiceover", new BridgeState(window, bridge), VoiceOver);
        return worked;
    }

    /// <summary>Reads the accessibility label of the window's content view.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The label, or <see langword="null"/> when the view has none.</returns>
    private static string? LabelOf(CocoaWindow window)
    {
        var native = NSApplication.SharedApplication.WindowWithWindowNumber((nint)window.NativeHandle);
        return native?.ContentView?.AccessibilityLabel;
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

    /// <summary>Presses the published button, steps the published slider, and reads the frame of an element in its parent's space.</summary>
    /// <param name="state">The window and its bridge.</param>
    /// <returns><see langword="true"/> when VoiceOver's actions reached the tree.</returns>
    private static bool Actions(BridgeState state)
    {
        using var tree = RunAccessibleTree.Full();
        state.Bridge.Attach(tree);
        tree.Changes.OnNext(new(AccessibleChangeKind.Name, RunAccessibleTree.DocumentId, null, null));
        var button = ElementOf(state.Window, RunAccessibleTree.ButtonId);
        var slider = ElementOf(state.Window, RunAccessibleTree.SliderId);
        if (button.IsNone || slider.IsNone)
        {
            return false;
        }

        var pressed = ObjectiveCMessages.SendBoolean(button, CocoaSelectors.AccessibilityPerformPress);
        var up = ObjectiveCMessages.SendBoolean(slider, CocoaSelectors.AccessibilityPerformIncrement);
        var down = ObjectiveCMessages.SendBoolean(slider, CocoaSelectors.AccessibilityPerformDecrement);
        var parentSpace = CocoaMessages.SendRect(button, NativeObjects.Selector("accessibilityFrameInParentSpace"u8));
        return pressed && up && down && parentSpace.Width > 0 && Reached(tree);
    }

    /// <summary>Tells whether what VoiceOver did reached the tree: one press of the button, and the slider moved up one step and down one.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool Reached(RunAccessibleTree tree) =>
        tree.Actions is [[RunAccessibleTree.ButtonId, _]]
        && tree.Values is [{ } first, { } second]
        && Math.Abs(first[1] - (RunAccessibleTree.SliderValue + RunAccessibleTree.SliderStep)) < double.Epsilon
        && Math.Abs(second[1] - (RunAccessibleTree.SliderValue - RunAccessibleTree.SliderStep)) < double.Epsilon;

    /// <summary>Asks the published field of three lines the questions VoiceOver asks of text.</summary>
    /// <param name="state">The window and its bridge.</param>
    /// <returns><see langword="true"/> when the answers are the lines and ranges of the text.</returns>
    private static bool Text(BridgeState state)
    {
        using var tree = RunAccessibleTree.Full();
        state.Bridge.Attach(tree);
        tree.Changes.OnNext(new(AccessibleChangeKind.Name, RunAccessibleTree.DocumentId, null, null));
        var field = ElementOf(state.Window, RunAccessibleTree.LinesId);
        if (field.IsNone)
        {
            return false;
        }

        var characters = ObjectiveCMessages.SendInteger(field, CocoaSelectors.AccessibilityNumberOfCharacters);
        var line = (long)ObjectiveCMessages.Send(field, CocoaSelectors.AccessibilityLineForIndex, (nuint)RunAccessibleTree.Lines.Length).ToPointer();
        var second = state.Bridge.StringForRange(RunAccessibleTree.LinesId, MacTextQueries.RangeForLine(RunAccessibleTree.Lines, 1));
        return characters == RunAccessibleTree.Lines.Length && line == LastLine && FoundationStrings.Read(second) == "two\n";
    }

    /// <summary>Finds the published element of a node among the view's accessibility children.</summary>
    /// <param name="window">The window.</param>
    /// <param name="id">The node's number.</param>
    /// <returns>The element, or none.</returns>
    private static ObjectiveCObject ElementOf(CocoaWindow window, int id)
    {
        var children = ObjectiveCMessages.Send(window.View, NativeObjects.Selector("accessibilityChildren"u8));
        var count = (int)ObjectiveCMessages.SendUnsigned(children, CocoaSelectors.Count);
        var wanted = MacElementActions.IdentifierOf(id);
        for (var i = 0; i < count; i++)
        {
            var child = ObjectiveCMessages.Send(children, CocoaSelectors.ObjectAtIndex, (nuint)i);
            if (FoundationStrings.Read(ObjectiveCMessages.Send(child, CocoaSelectors.AccessibilityIdentifier)) == wanted)
            {
                return child;
            }
        }

        return default;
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
