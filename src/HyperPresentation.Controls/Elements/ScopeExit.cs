// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>Runs an action when a scope is left, by any way, as a finally block does.</summary>
/// <param name="Action">What to run.</param>
[DebuggerDisplay("ScopeExit")]
public readonly record struct ScopeExit(Action Action) : IDisposable
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Action?.Invoke();
}
