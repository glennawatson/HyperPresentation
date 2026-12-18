// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Declarative;

/// <summary>
/// Names the part of a control that takes the elements a layout puts in its <c>children</c>. The build writes it on a control a
/// layout declares with <c>content</c>.
/// </summary>
/// <param name="property">The property that holds the part, a panel.</param>
[DebuggerDisplay("ContentElementAttribute: {Property}")]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ContentElementAttribute(string property) : Attribute
{
    /// <summary>Gets the property that holds the part.</summary>
    public string Property => property;
}
