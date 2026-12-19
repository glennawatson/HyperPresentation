// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS;

/// <summary>What one publish of the tree shares while it makes the elements.</summary>
/// <param name="tree">The tree.</param>
/// <param name="frame">How the view's points map to the screen.</param>
/// <param name="holds">Gives back the strings made for the calls.</param>
internal sealed class MacElementPublishing(IAccessibleTree tree, ScreenFrame frame, ObjectiveCRuntimeHolds holds)
{
    /// <summary>Gets the tree.</summary>
    internal IAccessibleTree Tree { get; } = tree;

    /// <summary>Gets how the view's points map to the screen.</summary>
    internal ScreenFrame Frame { get; } = frame;

    /// <summary>Gets the object that gives back the strings made for the calls.</summary>
    internal ObjectiveCRuntimeHolds Holds { get; } = holds;

    /// <summary>Gets or sets the element of the node with the keyboard, or none.</summary>
    internal ObjectiveCObject Focused { get; set; }
}
