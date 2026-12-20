// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>What the element generator needs to know of one marked class, as plain values so the build can cache it.</summary>
/// <param name="Namespace">The class's namespace, or empty for the global namespace.</param>
/// <param name="Name">The class's name.</param>
/// <param name="Shape">The element shape: 0 plain, 1 children, 2 rows.</param>
/// <param name="Orientation">The panel's direction as the value of its Orientation: 0 vertical, 1 horizontal.</param>
/// <param name="Uses">What the class's own code declares or calls, which decides the private members written for it.</param>
/// <param name="Observables">The observables of the class's own properties, as C#; text compares by value, which keeps the build's cache right.</param>
internal sealed record ElementModel(string Namespace, string Name, int Shape, int Orientation, ElementUses Uses, string Observables);
