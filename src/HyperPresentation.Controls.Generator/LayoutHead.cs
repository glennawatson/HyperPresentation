// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Json;

namespace HyperPresentation.Controls.Generator;

/// <summary>What the forward read of a layout has found of its head: the class, the view model and where the root starts.</summary>
[DebuggerDisplay("LayoutHead: root at {Root}")]
internal sealed class LayoutHead
{
    /// <summary>Gets or sets the class's value, or <see langword="null"/> before it is read.</summary>
    internal JsonNode? Class { get; set; }

    /// <summary>Gets or sets the view model's value, or <see langword="null"/>.</summary>
    internal JsonNode? ViewModel { get; set; }

    /// <summary>Gets or sets where the root element starts in the text, or -1 before it is found.</summary>
    internal int Root { get; set; } = -1;

    /// <summary>Gets or sets the interactions' value, or <see langword="null"/>.</summary>
    internal JsonNode? Interactions { get; set; }

    /// <summary>Gets or sets the window title's value, or <see langword="null"/>.</summary>
    internal JsonNode? Title { get; set; }

    /// <summary>Gets or sets the <c>translate</c> member's value, or <see langword="null"/> when there is none.</summary>
    internal JsonNode? Translate { get; set; }
}
