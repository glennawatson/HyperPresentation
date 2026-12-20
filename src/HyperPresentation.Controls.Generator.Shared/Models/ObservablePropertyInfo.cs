// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator.Models;

/// <summary>An observable a class declares for the build to write, as plain text so the build can cache it.</summary>
/// <param name="Modifiers">The property's modifiers, which its other half repeats.</param>
/// <param name="ValueType">The type of the values it gives, in C#.</param>
/// <param name="Name">The property's name.</param>
[DebuggerDisplay("ObservablePropertyInfo: {Name}")]
internal readonly record struct ObservablePropertyInfo(string Modifiers, string ValueType, string Name);
