// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Marks a control whose element members the build generates: the common settings every element has, and the children or rows
/// of its shape. Deriving from <see cref="Attribute"/> is what the compiler needs of any attribute.
/// </summary>
/// <param name="shape">The element interface the control implements.</param>
/// <param name="orientation">The direction a panel lays its children out in; unused by other shapes.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[DebuggerDisplay("GeneratedElement {Shape} {Orientation}")]
public sealed class GeneratedElementAttribute(ElementShape shape, Orientation orientation = Orientation.Vertical) : Attribute
{
    /// <summary>Gets the element interface the control implements.</summary>
    public ElementShape Shape { get; } = shape;

    /// <summary>Gets the direction a panel lays its children out in.</summary>
    public Orientation Orientation { get; } = orientation;
}
