// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>
/// The Metal classes the backend makes objects of. A class is only found once its framework is loaded, so they are looked up after
/// Metal made the device, never in a static table that could keep a lookup made too early.
/// </summary>
/// <param name="CompileOptions">The <c>MTLCompileOptions</c> class.</param>
/// <param name="RenderPipelineDescriptor">The <c>MTLRenderPipelineDescriptor</c> class.</param>
/// <param name="SamplerDescriptor">The <c>MTLSamplerDescriptor</c> class.</param>
/// <param name="TextureDescriptor">The <c>MTLTextureDescriptor</c> class.</param>
/// <param name="RenderPassDescriptor">The <c>MTLRenderPassDescriptor</c> class.</param>
[DebuggerDisplay("MetalClasses")]
public sealed record MetalClasses(
    ObjectiveCClass CompileOptions,
    ObjectiveCClass RenderPipelineDescriptor,
    ObjectiveCClass SamplerDescriptor,
    ObjectiveCClass TextureDescriptor,
    ObjectiveCClass RenderPassDescriptor)
{
    /// <summary>Looks up the classes, which Metal loaded when it made a device.</summary>
    /// <returns>The classes.</returns>
    public static MetalClasses Lookup() => new(
        ObjectiveCClass.Lookup("MTLCompileOptions"u8),
        ObjectiveCClass.Lookup("MTLRenderPipelineDescriptor"u8),
        ObjectiveCClass.Lookup("MTLSamplerDescriptor"u8),
        ObjectiveCClass.Lookup("MTLTextureDescriptor"u8),
        ObjectiveCClass.Lookup("MTLRenderPassDescriptor"u8));
}
