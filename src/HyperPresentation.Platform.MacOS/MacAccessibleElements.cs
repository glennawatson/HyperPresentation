// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS;

/// <summary>Describes elements to macOS.</summary>
internal static class MacAccessibleElements
{
    /// <summary>The deepest a tree is published, which no real window comes near.</summary>
    private const int MostDepth = 64;

    /// <summary>The value AppKit reads for a check box, radio button or switch that is on.</summary>
    private const nuint On = 1;

    /// <summary>The value AppKit reads for a check box, radio button or switch that is off.</summary>
    private const nuint Off = 0;

    /// <summary>Finds the document element: the first child of the first window.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The document, or <see langword="null"/> before the tree has one.</returns>
    internal static AccessibleNode? FindDocument(IAccessibleTree tree)
    {
        var application = tree.Get(tree.RootId);
        var window = application is { Children.Length: > 0 } ? tree.Get(application.Children[0]) : null;
        return window is { Children.Length: > 0 } ? tree.Get(window.Children[0]) : null;
    }

    /// <summary>Makes the elements for some nodes and, under each, its children's, as deep as the tree goes.</summary>
    /// <param name="publishing">What the publishing shares.</param>
    /// <param name="ids">The nodes.</param>
    /// <param name="parent">The element or view they are under.</param>
    /// <param name="parentFrame">The parent's frame on the screen, which each frame in the parent's space is measured from.</param>
    /// <param name="depth">How deep they are.</param>
    /// <returns>An autoreleased <c>NSArray</c> of the elements, which the parent retains when it is set as its children.</returns>
    internal static ObjectiveCObject Elements(MacElementPublishing publishing, int[] ids, ObjectiveCObject parent, in CoreGraphicsRect parentFrame, int depth)
    {
        List<nint> elements = [with(ids.Length)];
        foreach (var id in ids)
        {
            if (publishing.Tree.Get(id) is not { } node)
            {
                continue;
            }

            var frame = publishing.Frame.ToCocoa(node.Bounds);
            var element = Element(publishing, node, parent, frame);
            if (element.IsNone)
            {
                continue;
            }

            // The frame in the parent's space keeps the element in place when its parent moves, which a frame on the screen does not.
            NativeMethods.SendVoidRect(element.ToPointer(), CocoaSelectors.SetAccessibilityFrameInParentSpace.ToPointer(), MacElementActions.InParent(frame, parentFrame));
            Describe(publishing.Holds, element, node);
            if (id == publishing.Tree.FocusedId)
            {
                publishing.Focused = element;
            }

            if (node.Children.Length > 0 && depth < MostDepth)
            {
                ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityChildren, Elements(publishing, node.Children, element, frame, depth + 1));
            }

            elements.Add(element.ToPointer());
        }

        return CocoaArrays.Of(CollectionsMarshal.AsSpan(elements));
    }

    /// <summary>Makes the autoreleased element of a node.</summary>
    /// <param name="publishing">What the publishing shares.</param>
    /// <param name="node">The node.</param>
    /// <param name="parent">The element or view it is under.</param>
    /// <param name="frame">The node's frame on the screen, in points.</param>
    /// <returns>The element, or none when AppKit made none.</returns>
    internal static ObjectiveCObject Element(MacElementPublishing publishing, AccessibleNode node, ObjectiveCObject parent, in CoreGraphicsRect frame)
    {
        // The element is made from its own class, which answers VoiceOver's actions, and described by the setters Apple documents for
        // NSAccessibilityElement. The element copies its role and label, so the strings made for the calls are given back after them.
        var element = ObjectiveCMessages.Send(
            ObjectiveCMessages.Send(ObjectiveCMessages.Send(MacElementTargets.ClassOf().Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init),
            CocoaSelectors.Autorelease);
        if (element.IsNone)
        {
            return element;
        }

        FoundationStrings.SendVoid(publishing.Holds, element, CocoaSelectors.SetAccessibilityRole, MacRoles.RoleOf(node.Role, node.States));
        FoundationStrings.SendVoid(publishing.Holds, element, CocoaSelectors.SetAccessibilityLabel, node.Name);
        NativeMethods.SendVoidRect(element.ToPointer(), CocoaSelectors.SetAccessibilityFrame.ToPointer(), frame);
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityParent, parent);
        return element;
    }

    /// <summary>Gives an element its node's subrole, value, help and states.</summary>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    /// <param name="element">The element.</param>
    /// <param name="node">The node.</param>
    internal static void Describe(ObjectiveCRuntimeHolds holds, ObjectiveCObject element, AccessibleNode node)
    {
        if (MacRoles.SubroleOf(node.Role, node.LandmarkType) is { } subrole)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilitySubrole, subrole);
        }

        // The element's actions and text questions find their node by this.
        FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityIdentifier, MacElementActions.IdentifierOf(node.Id));
        DescribeValue(holds, element, node);
        var states = node.States;
        if (HelpOf(node) is { Length: > 0 } help)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityHelp, help);
        }

        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityEnabled, IsSet(states, AccessibleStates.Enabled));
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityFocused, IsSet(states, AccessibleStates.Focused));
        ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilitySelected, IsSet(states, AccessibleStates.Selected));
        if (IsSet(states, AccessibleStates.Expandable))
        {
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityExpanded, IsSet(states, AccessibleStates.Expanded));
        }
    }

    /// <summary>Makes an autoreleased <c>NSNumber</c> of a double.</summary>
    /// <param name="numbers">The <c>NSNumber</c> class.</param>
    /// <param name="value">The number.</param>
    /// <returns>The object.</returns>
    internal static ObjectiveCObject NumberOf(ObjectiveCObject numbers, double value) =>
        new(NativeMethods.SendDoubleArgument(numbers.ToPointer(), CocoaSelectors.NumberWithDouble.ToPointer(), value));

    /// <summary>Gives an element its node's value: its text, its heading level, whether it is on, or its place in a range.</summary>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    /// <param name="element">The element.</param>
    /// <param name="node">The node.</param>
    private static void DescribeValue(ObjectiveCRuntimeHolds holds, ObjectiveCObject element, AccessibleNode node)
    {
        if (node.Text is { } text)
        {
            FoundationStrings.SendVoid(holds, element, CocoaSelectors.SetAccessibilityValue, text.Value);
        }
        else if (node.HeadingLevel > 0)
        {
            // A heading's value is its level, as it is for the headings of a web page.
            var level = ObjectiveCMessages.Send(MacAccessibilityBridge.Numbers, CocoaSelectors.NumberWithInteger, (nuint)node.HeadingLevel);
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, level);
        }
        else if (node.Role is AccessibleRole.CheckBox or AccessibleRole.RadioButton or AccessibleRole.ToggleButton)
        {
            // AppKit reads a check box's, radio button's or switch's value as a number: 1 when on.
            var number = ObjectiveCMessages.Send(MacAccessibilityBridge.Numbers, CocoaSelectors.NumberWithInteger, IsSet(node.States, AccessibleStates.Checked) ? On : Off);
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, number);
        }
        else if (node.Value is { IsRange: true } range)
        {
            // A slider or other adjustable element reads its value as a number in a range, which increment and decrement move.
            var numbers = MacAccessibilityBridge.Numbers;
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityValue, NumberOf(numbers, range.Current));
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityMinValue, NumberOf(numbers, range.Minimum));
            ObjectiveCMessages.SendVoid(element, CocoaSelectors.SetAccessibilityMaxValue, NumberOf(numbers, range.Maximum));
        }
    }

    /// <summary>Gets the help VoiceOver speaks: what the element is, then what it does, as AppKit has one text for both.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The help, or empty.</returns>
    private static string HelpOf(AccessibleNode node)
    {
        if (node.Hint.Length == 0)
        {
            return node.Description;
        }

        return node.Description.Length == 0 ? node.Hint : $"{node.Description} {node.Hint}";
    }

    /// <summary>Tells whether a state is set.</summary>
    /// <param name="states">The states.</param>
    /// <param name="state">The state.</param>
    /// <returns><see langword="true"/> when it is set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsSet(AccessibleStates states, AccessibleStates state) => (states & state) != 0;
}
