// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Generator;

/// <summary>What one read of a layout has found of the layout's own members so far, as the stream passes them.</summary>
[DebuggerDisplay("LayoutHead: class {ClassSeen}, root {RootSeen}")]
internal sealed class LayoutHead : IDisposable
{
    /// <summary>Gets the names of the layout's members read so far.</summary>
    internal HashSet<string> Written { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets or sets the view's plan, made once the class is read.</summary>
    internal ViewPlan? Plan { get; set; }

    /// <summary>Gets or sets a value indicating whether the <c>class</c> member has been read.</summary>
    internal bool ClassSeen { get; set; }

    /// <summary>Gets or sets a value indicating whether the <c>root</c> member has been read.</summary>
    internal bool RootSeen { get; set; }

    /// <summary>Gets or sets a value indicating whether the <c>translate</c> member has been read.</summary>
    internal bool Translated { get; set; }

    /// <summary>Gets or sets the first member read that binds to the view model, or empty while there is none.</summary>
    internal string ViewModelUser { get; set; } = string.Empty;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Plan?.Dispose();
}
