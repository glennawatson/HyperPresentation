// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The accessibility element class of the bridge, and the way an element finds the node it stands for. The class is
/// <c>HyperPresentationAccessibilityElement</c>, derived from <c>NSAccessibilityElement</c> at run time so its instances can answer
/// VoiceOver's actions and text questions. An element names its node by its accessibility identifier and finds its bridge by walking up
/// its parents to the window's content view, so no element holds a managed object that would have to be freed with it.
/// </summary>
/// <remarks>Sources: NSAccessibilityElement, which is made to be subclassed, and NSAccessibilityProtocol accessibilityParent and accessibilityIdentifier.</remarks>
[SupportedOSPlatform("macos26.0")]
internal static class MacElementTargets
{
    /// <summary>The most parents an element is followed up, which no real tree is deeper than.</summary>
    private const int MostDepth = 80;

    /// <summary>Gets the name of the element class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationAccessibilityElement"u8;

    /// <summary>Finds the element class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSAccessibilityElement"u8), ClassName, MacElementCallbacks.Methods());

    /// <summary>Finds the node and the bridge an element stands for.</summary>
    /// <param name="element">The element AppKit called.</param>
    /// <returns>The target, or <see langword="null"/> for an element that names no node or has left its window.</returns>
    internal static MacElementTarget? Find(ObjectiveCObject element)
    {
        if (!MacElementActions.TryReadId(FoundationStrings.Read(ObjectiveCMessages.Send(element, CocoaSelectors.AccessibilityIdentifier)), out var id))
        {
            return null;
        }

        var kind = ClassOf();
        var view = ObjectiveCMessages.Send(element, CocoaSelectors.AccessibilityParent);
        for (var depth = 0; depth < MostDepth && kind.Holds(view, CocoaSelectors.IsKindOfClass); depth++)
        {
            view = ObjectiveCMessages.Send(view, CocoaSelectors.AccessibilityParent);
        }

        var window = view.IsNone ? ObjectiveCObject.None : ObjectiveCMessages.Send(view, CocoaSelectors.Window);
        return CocoaWindow.Of(window)?.Accessibility is MacAccessibilityBridge bridge ? new(bridge, id) : null;
    }
}
