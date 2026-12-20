// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>Settings only a layout gives a property grid, so the layout's own build has to find their properties.</summary>
public sealed class LayoutSettings
{
    /// <summary>Gets or sets the volume.</summary>
    public int Volume { get; set; } = 1;
}
