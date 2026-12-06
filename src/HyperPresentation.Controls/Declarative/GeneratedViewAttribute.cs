// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Declarative;

/// <summary>Marks a class the HyperPresentation source generator built from a JSON layout, so the analyzers can check how it is used.</summary>
/// <param name="layout">The layout file the class was built from.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[DebuggerDisplay("GeneratedView: {Layout}")]
public sealed class GeneratedViewAttribute(string layout) : Attribute
{
    /// <summary>Gets the layout file the class was built from.</summary>
    public string Layout { get; } = layout;
}
