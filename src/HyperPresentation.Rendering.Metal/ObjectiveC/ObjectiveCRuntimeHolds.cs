// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Takes and gives back holds with <c>objc_retain</c> and <c>objc_release</c>, the functions ARC code calls
/// (https://clang.llvm.org/docs/AutomaticReferenceCounting.html#runtime-support), which skip the message dispatch that sending
/// <c>retain</c> and <c>release</c> costs. An owner keeps one, so taking a hold allocates nothing.
/// </summary>
public sealed class ObjectiveCRuntimeHolds : IObjectiveCHolds
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Retain(nint handle) => _ = NativeMethods.Retain(handle);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Release(nint handle) => NativeMethods.Release(handle);
}
