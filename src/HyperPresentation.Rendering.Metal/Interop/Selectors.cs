// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>
/// The selectors the Metal backend sends, registered once when the type is first used and the same for the life of the process.
/// Registering a selector needs no framework loaded, so the table can be built before Metal is. Only a Mac can register them.
/// </summary>
public static class Selectors
{
    /// <summary>Gets <c>alloc</c>.</summary>
    public static ObjectiveCSelector Alloc { get; } = ObjectiveCSelector.Register("alloc"u8);

    /// <summary>Gets <c>init</c>.</summary>
    public static ObjectiveCSelector Init { get; } = ObjectiveCSelector.Register("init"u8);

    /// <summary>Gets <c>nextDrawable</c>.</summary>
    public static ObjectiveCSelector NextDrawable { get; } = ObjectiveCSelector.Register("nextDrawable"u8);

    /// <summary>Gets <c>texture</c>.</summary>
    public static ObjectiveCSelector Texture { get; } = ObjectiveCSelector.Register("texture"u8);

    /// <summary>Gets <c>setTexture:</c>.</summary>
    public static ObjectiveCSelector SetTexture { get; } = ObjectiveCSelector.Register("setTexture:"u8);

    /// <summary>Gets <c>commandBuffer</c>.</summary>
    public static ObjectiveCSelector CommandBuffer { get; } = ObjectiveCSelector.Register("commandBuffer"u8);

    /// <summary>Gets <c>renderCommandEncoderWithDescriptor:</c>.</summary>
    public static ObjectiveCSelector RenderCommandEncoder { get; } = ObjectiveCSelector.Register("renderCommandEncoderWithDescriptor:"u8);

    /// <summary>Gets <c>setRenderPipelineState:</c>.</summary>
    public static ObjectiveCSelector SetRenderPipelineState { get; } = ObjectiveCSelector.Register("setRenderPipelineState:"u8);

    /// <summary>Gets <c>setVertexBuffer:offset:atIndex:</c>.</summary>
    public static ObjectiveCSelector SetVertexBuffer { get; } = ObjectiveCSelector.Register("setVertexBuffer:offset:atIndex:"u8);

    /// <summary>Gets <c>setVertexBytes:length:atIndex:</c>.</summary>
    public static ObjectiveCSelector SetVertexBytes { get; } = ObjectiveCSelector.Register("setVertexBytes:length:atIndex:"u8);

    /// <summary>Gets <c>setFragmentTexture:atIndex:</c>.</summary>
    public static ObjectiveCSelector SetFragmentTexture { get; } = ObjectiveCSelector.Register("setFragmentTexture:atIndex:"u8);

    /// <summary>Gets <c>setScissorRect:</c>.</summary>
    public static ObjectiveCSelector SetScissorRect { get; } = ObjectiveCSelector.Register("setScissorRect:"u8);

    /// <summary>Gets <c>setFragmentSamplerState:atIndex:</c>.</summary>
    public static ObjectiveCSelector SetFragmentSamplerState { get; } = ObjectiveCSelector.Register("setFragmentSamplerState:atIndex:"u8);

    /// <summary>Gets <c>drawPrimitives:vertexStart:vertexCount:</c>.</summary>
    public static ObjectiveCSelector DrawPrimitives { get; } = ObjectiveCSelector.Register("drawPrimitives:vertexStart:vertexCount:"u8);

    /// <summary>Gets <c>endEncoding</c>.</summary>
    public static ObjectiveCSelector EndEncoding { get; } = ObjectiveCSelector.Register("endEncoding"u8);

    /// <summary>Gets <c>presentDrawable:</c>.</summary>
    public static ObjectiveCSelector PresentDrawable { get; } = ObjectiveCSelector.Register("presentDrawable:"u8);

    /// <summary>Gets <c>commit</c>.</summary>
    public static ObjectiveCSelector Commit { get; } = ObjectiveCSelector.Register("commit"u8);

    /// <summary>Gets <c>status</c>.</summary>
    public static ObjectiveCSelector Status { get; } = ObjectiveCSelector.Register("status"u8);

    /// <summary>Gets <c>error</c>.</summary>
    public static ObjectiveCSelector Error { get; } = ObjectiveCSelector.Register("error"u8);

    /// <summary>Gets <c>code</c>.</summary>
    public static ObjectiveCSelector Code { get; } = ObjectiveCSelector.Register("code"u8);

    /// <summary>Gets <c>waitUntilCompleted</c>.</summary>
    public static ObjectiveCSelector WaitUntilCompleted { get; } = ObjectiveCSelector.Register("waitUntilCompleted"u8);

    /// <summary>Gets <c>newCommandQueue</c>.</summary>
    public static ObjectiveCSelector NewCommandQueue { get; } = ObjectiveCSelector.Register("newCommandQueue"u8);

    /// <summary>Gets <c>newLibraryWithSource:options:error:</c>.</summary>
    public static ObjectiveCSelector NewLibraryWithSource { get; } = ObjectiveCSelector.Register("newLibraryWithSource:options:error:"u8);

    /// <summary>Gets <c>newFunctionWithName:</c>.</summary>
    public static ObjectiveCSelector NewFunctionWithName { get; } = ObjectiveCSelector.Register("newFunctionWithName:"u8);

    /// <summary>Gets <c>setVertexFunction:</c>.</summary>
    public static ObjectiveCSelector SetVertexFunction { get; } = ObjectiveCSelector.Register("setVertexFunction:"u8);

    /// <summary>Gets <c>setFragmentFunction:</c>.</summary>
    public static ObjectiveCSelector SetFragmentFunction { get; } = ObjectiveCSelector.Register("setFragmentFunction:"u8);

    /// <summary>Gets <c>colorAttachments</c>.</summary>
    public static ObjectiveCSelector ColorAttachments { get; } = ObjectiveCSelector.Register("colorAttachments"u8);

    /// <summary>Gets <c>objectAtIndexedSubscript:</c>.</summary>
    public static ObjectiveCSelector ObjectAtIndexedSubscript { get; } = ObjectiveCSelector.Register("objectAtIndexedSubscript:"u8);

    /// <summary>Gets <c>setPixelFormat:</c>.</summary>
    public static ObjectiveCSelector SetPixelFormat { get; } = ObjectiveCSelector.Register("setPixelFormat:"u8);

    /// <summary>Gets <c>setBlendingEnabled:</c>.</summary>
    public static ObjectiveCSelector SetBlendingEnabled { get; } = ObjectiveCSelector.Register("setBlendingEnabled:"u8);

    /// <summary>Gets <c>setSourceRGBBlendFactor:</c>.</summary>
    public static ObjectiveCSelector SetSourceRgbBlendFactor { get; } = ObjectiveCSelector.Register("setSourceRGBBlendFactor:"u8);

    /// <summary>Gets <c>setSourceAlphaBlendFactor:</c>.</summary>
    public static ObjectiveCSelector SetSourceAlphaBlendFactor { get; } = ObjectiveCSelector.Register("setSourceAlphaBlendFactor:"u8);

    /// <summary>Gets <c>setDestinationRGBBlendFactor:</c>.</summary>
    public static ObjectiveCSelector SetDestinationRgbBlendFactor { get; } = ObjectiveCSelector.Register("setDestinationRGBBlendFactor:"u8);

    /// <summary>Gets <c>setDestinationAlphaBlendFactor:</c>.</summary>
    public static ObjectiveCSelector SetDestinationAlphaBlendFactor { get; } = ObjectiveCSelector.Register("setDestinationAlphaBlendFactor:"u8);

    /// <summary>Gets <c>newRenderPipelineStateWithDescriptor:error:</c>.</summary>
    public static ObjectiveCSelector NewRenderPipelineState { get; } = ObjectiveCSelector.Register("newRenderPipelineStateWithDescriptor:error:"u8);

    /// <summary>Gets <c>setMinFilter:</c>.</summary>
    public static ObjectiveCSelector SetMinFilter { get; } = ObjectiveCSelector.Register("setMinFilter:"u8);

    /// <summary>Gets <c>setMagFilter:</c>.</summary>
    public static ObjectiveCSelector SetMagFilter { get; } = ObjectiveCSelector.Register("setMagFilter:"u8);

    /// <summary>Gets <c>newSamplerStateWithDescriptor:</c>.</summary>
    public static ObjectiveCSelector NewSamplerState { get; } = ObjectiveCSelector.Register("newSamplerStateWithDescriptor:"u8);

    /// <summary>Gets <c>texture2DDescriptorWithPixelFormat:width:height:mipmapped:</c>.</summary>
    public static ObjectiveCSelector Texture2DDescriptor { get; } = ObjectiveCSelector.Register("texture2DDescriptorWithPixelFormat:width:height:mipmapped:"u8);

    /// <summary>Gets <c>setUsage:</c>.</summary>
    public static ObjectiveCSelector SetUsage { get; } = ObjectiveCSelector.Register("setUsage:"u8);

    /// <summary>Gets <c>newTextureWithDescriptor:</c>.</summary>
    public static ObjectiveCSelector NewTexture { get; } = ObjectiveCSelector.Register("newTextureWithDescriptor:"u8);

    /// <summary>Gets <c>replaceRegion:mipmapLevel:withBytes:bytesPerRow:</c>.</summary>
    public static ObjectiveCSelector ReplaceRegion { get; } = ObjectiveCSelector.Register("replaceRegion:mipmapLevel:withBytes:bytesPerRow:"u8);

    /// <summary>Gets <c>getBytes:bytesPerRow:fromRegion:mipmapLevel:</c>.</summary>
    public static ObjectiveCSelector GetBytes { get; } = ObjectiveCSelector.Register("getBytes:bytesPerRow:fromRegion:mipmapLevel:"u8);

    /// <summary>Gets <c>storageMode</c>.</summary>
    public static ObjectiveCSelector StorageMode { get; } = ObjectiveCSelector.Register("storageMode"u8);

    /// <summary>Gets <c>blitCommandEncoder</c>.</summary>
    public static ObjectiveCSelector BlitCommandEncoder { get; } = ObjectiveCSelector.Register("blitCommandEncoder"u8);

    /// <summary>Gets <c>synchronizeResource:</c>.</summary>
    public static ObjectiveCSelector SynchronizeResource { get; } = ObjectiveCSelector.Register("synchronizeResource:"u8);

    /// <summary>Gets <c>newBufferWithLength:options:</c>.</summary>
    public static ObjectiveCSelector NewBuffer { get; } = ObjectiveCSelector.Register("newBufferWithLength:options:"u8);

    /// <summary>Gets <c>contents</c>.</summary>
    public static ObjectiveCSelector Contents { get; } = ObjectiveCSelector.Register("contents"u8);

    /// <summary>Gets <c>setDevice:</c>.</summary>
    public static ObjectiveCSelector SetDevice { get; } = ObjectiveCSelector.Register("setDevice:"u8);

    /// <summary>Gets <c>setFramebufferOnly:</c>.</summary>
    public static ObjectiveCSelector SetFramebufferOnly { get; } = ObjectiveCSelector.Register("setFramebufferOnly:"u8);

    /// <summary>Gets <c>setDrawableSize:</c>.</summary>
    public static ObjectiveCSelector SetDrawableSize { get; } = ObjectiveCSelector.Register("setDrawableSize:"u8);

    /// <summary>Gets <c>setStoreAction:</c>.</summary>
    public static ObjectiveCSelector SetStoreAction { get; } = ObjectiveCSelector.Register("setStoreAction:"u8);

    /// <summary>Gets <c>setLoadAction:</c>.</summary>
    public static ObjectiveCSelector SetLoadAction { get; } = ObjectiveCSelector.Register("setLoadAction:"u8);

    /// <summary>Gets <c>setClearColor:</c>.</summary>
    public static ObjectiveCSelector SetClearColor { get; } = ObjectiveCSelector.Register("setClearColor:"u8);

    /// <summary>Gets <c>localizedDescription</c>.</summary>
    public static ObjectiveCSelector LocalizedDescription { get; } = ObjectiveCSelector.Register("localizedDescription"u8);
}
