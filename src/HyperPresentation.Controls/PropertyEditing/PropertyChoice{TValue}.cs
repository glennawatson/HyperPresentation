// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>One of the choices of a property edited with <see cref="PropertyEditors.Choice{TValue}"/>.</summary>
/// <typeparam name="TValue">The type of the choices' values.</typeparam>
/// <param name="Text">The choice as it is shown.</param>
/// <param name="Value">The value the property takes.</param>
[DebuggerDisplay("PropertyChoice: {Text}")]
public readonly record struct PropertyChoice<TValue>(string Text, TValue Value);
