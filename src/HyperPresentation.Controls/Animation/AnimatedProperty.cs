// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Animation;

/// <summary>
/// A numeric property of an element that a storyboard can move, given by the two methods that read and write it, so it needs no
/// reflection and works in a trimmed app. <see cref="AnimatedProperties"/> has the ones every element has.
/// </summary>
/// <param name="Name">The property's name, for debugging.</param>
/// <param name="Read">Reads the value of an element.</param>
/// <param name="Write">Writes the value of an element.</param>
[DebuggerDisplay("AnimatedProperty: {Name}")]
public sealed record AnimatedProperty(string Name, Func<IElement, double> Read, Action<IElement, double> Write);
