// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Declarative;

/// <summary>
/// Names the signal that reports the user's changes to a property, which is what lets a JSON layout bind the property both ways:
/// the generated code sets the property from the view model and writes the signal's values back. Put it on the properties of
/// your own element types to make them bindable both ways too.
/// </summary>
/// <param name="signal">The name of the element's <see cref="IObservable{T}"/> property that reports the user's changes.</param>
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
[DebuggerDisplay("UserChanges: {Signal}")]
public sealed class UserChangesAttribute(string signal) : Attribute
{
    /// <summary>Gets the name of the signal.</summary>
    public string Signal { get; } = signal;
}
