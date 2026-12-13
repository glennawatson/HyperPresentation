// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The shape of the content a <see cref="Skeleton"/> stands in for.</summary>
public enum SkeletonShape
{
    /// <summary>Lines of text, the last one shorter.</summary>
    Text = 0,

    /// <summary>A block, such as a picture or a card.</summary>
    Block = 1,

    /// <summary>A circle, such as an avatar.</summary>
    Circle = 2,
}
