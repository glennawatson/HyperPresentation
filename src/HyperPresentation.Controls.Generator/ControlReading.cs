// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>What one read of a control's declaration has found so far.</summary>
/// <param name="problems">Takes what is wrong, or <see langword="null"/>.</param>
[DebuggerDisplay("ControlReading: {ClassName}")]
internal sealed class ControlReading(List<ControlProblem>? problems)
{
    /// <summary>Gets or sets a value indicating whether the layout has a <c>control</c> member.</summary>
    internal bool Declared { get; set; }

    /// <summary>Gets or sets the class as written.</summary>
    internal string ClassName { get; set; } = string.Empty;

    /// <summary>Gets or sets where the class is written.</summary>
    internal TextSpan ClassSpan { get; set; }

    /// <summary>Gets or sets where a view model is named, or <see langword="null"/>.</summary>
    internal TextSpan? ViewModelSpan { get; set; }

    /// <summary>Gets or sets the property of the part that takes children.</summary>
    internal string Content { get; set; } = string.Empty;

    /// <summary>Gets or sets where the content is named.</summary>
    internal TextSpan ContentSpan { get; set; }

    /// <summary>Gets the members read.</summary>
    internal List<ControlMember> Members { get; } = [];

    /// <summary>Gets the names the members take.</summary>
    internal HashSet<string> MemberNames { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the types of the tree's named elements, by the properties they become.</summary>
    internal Dictionary<string, string> Parts { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the element types the tree mentions.</summary>
    internal HashSet<string> Uses { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Notes a problem.</summary>
    /// <param name="span">Where it is.</param>
    /// <param name="message">What is wrong.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Report(TextSpan span, string message) => problems?.Add(new(span, message));
}
