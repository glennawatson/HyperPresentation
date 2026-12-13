// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a property in a <see cref="PropertyGrid"/> holds, which picks its editor.</summary>
public enum PropertyKind
{
    /// <summary>Text, edited in a text field.</summary>
    Text = 0,

    /// <summary>A number, written with the invariant culture, edited in a number box.</summary>
    Number = 1,

    /// <summary>On or off, written <c>true</c> or <c>false</c>, edited with a switch.</summary>
    Toggle = 2,

    /// <summary>One of the property's choices, edited in a combo box.</summary>
    Choice = 3,
}
