// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a <see cref="Shape"/> draws.</summary>
public enum ShapeKind
{
    /// <summary>A rectangle with square corners.</summary>
    Rectangle = 0,

    /// <summary>A rectangle with the look's rounded corners.</summary>
    RoundedRectangle = 1,

    /// <summary>An ellipse that fills the shape's box.</summary>
    Ellipse = 2,

    /// <summary>A line from the top left corner of the box to the bottom right.</summary>
    Line = 3,
}
