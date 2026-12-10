// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>The selectors a frame is drawn with, registered once through the Objective-C runtime the bindings provide.</summary>
internal static class Selectors
{
    /// <summary>Gets <c>nextDrawable</c>.</summary>
    internal static nint NextDrawable { get; } = ObjCRuntime.Selector.GetHandle("nextDrawable");

    /// <summary>Gets <c>texture</c>.</summary>
    internal static nint Texture { get; } = ObjCRuntime.Selector.GetHandle("texture");

    /// <summary>Gets <c>setTexture:</c>.</summary>
    internal static nint SetTexture { get; } = ObjCRuntime.Selector.GetHandle("setTexture:");

    /// <summary>Gets <c>commandBuffer</c>.</summary>
    internal static nint CommandBuffer { get; } = ObjCRuntime.Selector.GetHandle("commandBuffer");

    /// <summary>Gets <c>renderCommandEncoderWithDescriptor:</c>.</summary>
    internal static nint RenderCommandEncoder { get; } = ObjCRuntime.Selector.GetHandle("renderCommandEncoderWithDescriptor:");

    /// <summary>Gets <c>setRenderPipelineState:</c>.</summary>
    internal static nint SetRenderPipelineState { get; } = ObjCRuntime.Selector.GetHandle("setRenderPipelineState:");

    /// <summary>Gets <c>setVertexBuffer:offset:atIndex:</c>.</summary>
    internal static nint SetVertexBuffer { get; } = ObjCRuntime.Selector.GetHandle("setVertexBuffer:offset:atIndex:");

    /// <summary>Gets <c>setVertexBytes:length:atIndex:</c>.</summary>
    internal static nint SetVertexBytes { get; } = ObjCRuntime.Selector.GetHandle("setVertexBytes:length:atIndex:");

    /// <summary>Gets <c>setFragmentTexture:atIndex:</c>.</summary>
    internal static nint SetFragmentTexture { get; } = ObjCRuntime.Selector.GetHandle("setFragmentTexture:atIndex:");

    /// <summary>Gets <c>setScissorRect:</c>.</summary>
    internal static nint SetScissorRect { get; } = ObjCRuntime.Selector.GetHandle("setScissorRect:");

    /// <summary>Gets <c>setFragmentSamplerState:atIndex:</c>.</summary>
    internal static nint SetFragmentSamplerState { get; } = ObjCRuntime.Selector.GetHandle("setFragmentSamplerState:atIndex:");

    /// <summary>Gets <c>drawPrimitives:vertexStart:vertexCount:</c>.</summary>
    internal static nint DrawPrimitives { get; } = ObjCRuntime.Selector.GetHandle("drawPrimitives:vertexStart:vertexCount:");

    /// <summary>Gets <c>endEncoding</c>.</summary>
    internal static nint EndEncoding { get; } = ObjCRuntime.Selector.GetHandle("endEncoding");

    /// <summary>Gets <c>presentDrawable:</c>.</summary>
    internal static nint PresentDrawable { get; } = ObjCRuntime.Selector.GetHandle("presentDrawable:");

    /// <summary>Gets <c>commit</c>.</summary>
    internal static nint Commit { get; } = ObjCRuntime.Selector.GetHandle("commit");
}
