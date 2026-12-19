// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>A named element of a control a layout declares, which the control's class has as a property.</summary>
/// <param name="Name">The property's name.</param>
/// <param name="TypeName">The element's type, as the layout writes it.</param>
internal readonly record struct ControlPart(string Name, string TypeName);
