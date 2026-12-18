// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// Takes and gives back holds on Objective-C objects, following the ownership rule that whoever keeps an object it did not make with
/// <c>alloc</c>, <c>new</c>, <c>copy</c> or a <c>Create</c> function retains it, and whoever owns an object releases it exactly once
/// (https://developer.apple.com/library/archive/documentation/Cocoa/Conceptual/MemoryMgmt/Articles/mmRules.html).
/// <c>ObjectiveCRuntimeHolds</c> asks the runtime; tests count with their own.
/// </summary>
public interface IObjectiveCHolds
{
    /// <summary>Takes a hold on an object, which is never 0.</summary>
    /// <param name="handle">The object.</param>
    void Retain(nint handle);

    /// <summary>Gives back a hold on an object, which is never 0.</summary>
    /// <param name="handle">The object.</param>
    void Release(nint handle);
}
