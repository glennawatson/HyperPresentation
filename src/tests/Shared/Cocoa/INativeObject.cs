// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An Objective-C object a test holds.</summary>
internal interface INativeObject : IDisposable
{
    /// <summary>Gets the object, which is none for <c>nil</c>.</summary>
    ObjectiveCObject Object { get; }
}
