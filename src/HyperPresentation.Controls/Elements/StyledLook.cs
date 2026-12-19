// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>The look an element's style gave it, kept until the look around it or the style changes, so drawing it again makes nothing.</summary>
/// <param name="Around">The look around the element.</param>
/// <param name="Name">The style's name.</param>
/// <param name="Look">The look with the style, or the look around it when the theme has no such style.</param>
[DebuggerDisplay("StyledLook: {Name}")]
internal sealed record StyledLook(ControlLook Around, string Name, ControlLook Look);
