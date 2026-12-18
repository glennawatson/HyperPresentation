// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A control built from parts it adds itself: a panel to measure and draw, and a single control to a layout, which sets its
/// properties and wires its signals but gives it no <c>children</c>, <c>itemViews</c> or <c>contentView</c>. List it beside
/// <see cref="IGenerated"/>, with <see cref="IHorizontal"/> as well for parts that run across.
/// </summary>
public interface IComposedControl : IPanel;
