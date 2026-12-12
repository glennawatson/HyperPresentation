// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>One binding of an element property to a view model path, while the layout is read.</summary>
/// <param name="Context">The reading.</param>
/// <param name="Plan">The view's plan.</param>
/// <param name="Element">The element.</param>
/// <param name="Property">The element's bound property.</param>
/// <param name="Path">The resolved path.</param>
/// <param name="Options">What the binding asks for.</param>
[DebuggerDisplay("BindingLink: {Property.Name} to {Options.Member}")]
internal sealed record BindingLink(LayoutContext Context, ViewPlan Plan, ElementPlan Element, IPropertySymbol Property, PathPlan Path, BindingOptions Options);
