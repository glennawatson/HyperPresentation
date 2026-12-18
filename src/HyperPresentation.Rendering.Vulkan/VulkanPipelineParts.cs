// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Builds the individual objects of <see cref="VulkanPipelines"/>.</summary>
public static class VulkanPipelineParts
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int InfoSize = 160;

    /// <summary>The size of one structure that other structures point to.</summary>
    private const int PartSize = VulkanPipelineState.PartSize;

    /// <summary>The number of bytes in a SPIR-V word.</summary>
    private const int WordSize = 4;

    /// <summary>The number of shader stages in a pipeline: vertex and fragment.</summary>
    private const uint StageCount = 2;

    /// <summary>The slot of the vertex input state in the state buffer.</summary>
    private const int VertexInputSlot = 0;

    /// <summary>The slot of the input assembly state in the state buffer.</summary>
    private const int AssemblySlot = 1;

    /// <summary>The slot of the viewport state in the state buffer.</summary>
    private const int ViewportSlot = 2;

    /// <summary>The slot of the rasterization state in the state buffer.</summary>
    private const int RasterizationSlot = 3;

    /// <summary>The slot of the multisample state in the state buffer.</summary>
    private const int MultisampleSlot = 4;

    /// <summary>The slot of the blend attachment state in the state buffer.</summary>
    private const int BlendAttachmentSlot = 5;

    /// <summary>The slot of the blend state in the state buffer.</summary>
    private const int BlendSlot = 6;

    /// <summary>The number of state slots.</summary>
    private const int SlotCount = 7;

    /// <summary>The bind point for graphics pipelines.</summary>
    private const uint GraphicsBindPoint = 0;

    /// <summary>The unused base pipeline index in a pipeline create info.</summary>
    private const int NoBasePipeline = -1;

    /// <summary>Destroys every object of a <see cref="VulkanPipelines"/>.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines.</param>
    public static void Destroy(VulkanContext context, VulkanPipelines pipelines)
    {
        var device = context.Device;
        NativeMethods.DestroyPipeline(device, pipelines.TilePipeline);
        NativeMethods.DestroyPipeline(device, pipelines.SolidPipeline);
        NativeMethods.DestroySampler(device, pipelines.NearestSampler);
        NativeMethods.DestroySampler(device, pipelines.LinearSampler);
        foreach (var pool in pipelines.DescriptorPools)
        {
            NativeMethods.DestroyDescriptorPool(device, pool);
        }

        NativeMethods.DestroyPipelineLayout(device, pipelines.PipelineLayout);
        NativeMethods.DestroyDescriptorSetLayout(device, pipelines.SetLayout);
        NativeMethods.DestroyRenderPass(device, pipelines.RenderPass);
    }

    /// <summary>Destroys the shader modules once the pipelines that use them exist.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="vertex">The vertex shader module.</param>
    /// <param name="tileFragment">The tile fragment shader module.</param>
    /// <param name="solidFragment">The solid fragment shader module.</param>
    public static void DestroyShaderModules(VulkanContext context, ulong vertex, ulong tileFragment, ulong solidFragment)
    {
        NativeMethods.DestroyShaderModule(context.Device, vertex);
        NativeMethods.DestroyShaderModule(context.Device, tileFragment);
        NativeMethods.DestroyShaderModule(context.Device, solidFragment);
    }

    /// <summary>Creates the render pass that draws onto the frame image and keeps what it held.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <returns>The render pass.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the render pass.</exception>
    public static ulong CreateRenderPass(VulkanContext context)
    {
        Span<byte> attachment = stackalloc byte[PartSize];
        var description = new VkWriter(attachment);
        description.U32(0);
        description.U32(VkEnums.FormatB8G8R8A8Unorm);
        description.U32(1);
        description.U32(VkEnums.LoadOpLoad);
        description.U32(VkEnums.StoreOpStore);
        description.U32(VkEnums.LoadOpDontCare);
        description.U32(VkEnums.StoreOpDontCare);
        description.U32(VkEnums.LayoutColorAttachment);
        description.U32(VkEnums.LayoutColorAttachment);

        Span<byte> reference = stackalloc byte[PartSize];
        var attachmentReference = new VkWriter(reference);
        attachmentReference.U32(0);
        attachmentReference.U32(VkEnums.LayoutColorAttachment);

        Span<byte> subpass = stackalloc byte[PartSize];
        var subpassWriter = new VkWriter(subpass);
        subpassWriter.U32(0);
        subpassWriter.U32(GraphicsBindPoint);
        subpassWriter.U32(0);
        subpassWriter.Pointer(0);
        subpassWriter.U32(1);
        subpassWriter.Pointer(VkWriter.AddressOf(reference));
        subpassWriter.Pointer(0);
        subpassWriter.Pointer(0);
        subpassWriter.U32(0);
        subpassWriter.Pointer(0);

        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.RenderPassCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(attachment));
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(subpass));
        create.U32(0);
        create.Pointer(0);
        return VkResults.Made(NativeMethods.CreateRenderPass(context.Device, info, out var renderPass), renderPass, "The GPU rejected the render pass.");
    }

    /// <summary>Creates the layout of a descriptor set holding one sampled tile.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the layout.</exception>
    public static ulong CreateSetLayout(VulkanContext context)
    {
        Span<byte> binding = stackalloc byte[PartSize];
        var bindingWriter = new VkWriter(binding);
        bindingWriter.U32(0);
        bindingWriter.U32(VkEnums.DescriptorCombinedImageSampler);
        bindingWriter.U32(1);
        bindingWriter.U32(VkEnums.ShaderStageFragment);
        bindingWriter.Pointer(0);

        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.DescriptorSetLayoutCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(binding));
        return VkResults.Made(NativeMethods.CreateDescriptorSetLayout(context.Device, info, out var layout), layout, "The GPU rejected the descriptor set layout.");
    }

    /// <summary>Creates the pipeline layout: one tile descriptor set and the push constants.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="setLayout">The descriptor set layout.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the layout.</exception>
    public static ulong CreatePipelineLayout(VulkanContext context, ulong setLayout)
    {
        Span<byte> range = stackalloc byte[PartSize];
        var rangeWriter = new VkWriter(range);
        rangeWriter.U32(VkEnums.PushConstantStages);
        rangeWriter.U32(0);
        rangeWriter.U32(VkEnums.PushConstantSize);

        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.PipelineLayoutCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in setLayout)));
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(range));
        return VkResults.Made(NativeMethods.CreatePipelineLayout(context.Device, info, out var layout), layout, "The GPU rejected the pipeline layout.");
    }

    /// <summary>Creates a pool the tile descriptor sets come from.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <returns>The pool.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the pool.</exception>
    public static ulong CreateDescriptorPool(VulkanContext context)
    {
        Span<byte> size = stackalloc byte[PartSize];
        var sizeWriter = new VkWriter(size);
        sizeWriter.U32(VkEnums.DescriptorCombinedImageSampler);
        sizeWriter.U32(VulkanPipelines.MaxTiles);

        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.DescriptorPoolCreateInfoType);
        create.Pointer(0);
        create.U32(VkEnums.DescriptorPoolFreeable);
        create.U32(VulkanPipelines.MaxTiles);
        create.U32(1);
        create.Pointer(VkWriter.AddressOf(size));
        return VkResults.Made(NativeMethods.CreateDescriptorPool(context.Device, info, out var pool), pool, "The GPU rejected the descriptor pool.");
    }

    /// <summary>Creates a sampler that clamps at the edges.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="filter">The filter, nearest or linear.</param>
    /// <returns>The sampler.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the sampler.</exception>
    public static ulong CreateSampler(VulkanContext context, uint filter)
    {
        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.SamplerCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(filter);
        create.U32(filter);
        create.U32(0);
        create.U32(VkEnums.AddressClampToEdge);
        create.U32(VkEnums.AddressClampToEdge);
        create.U32(VkEnums.AddressClampToEdge);
        create.F32(0);
        create.U32(0);
        create.F32(1);
        create.U32(0);
        create.U32(0);
        create.F32(0);
        create.F32(0);
        create.U32(0);
        create.U32(0);
        return VkResults.Made(NativeMethods.CreateSampler(context.Device, info, out var sampler), sampler, "The GPU rejected the sampler.");
    }

    /// <summary>Creates a shader module from SPIR-V.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="code">The SPIR-V bytes.</param>
    /// <returns>The module.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the shader.</exception>
    public static ulong CreateShaderModule(VulkanContext context, ReadOnlySpan<byte> code)
    {
        // SPIR-V is read as 32 bit words, so the bytes are copied to memory that is aligned for them.
        var words = new uint[code.Length / WordSize];
        code.CopyTo(MemoryMarshal.AsBytes(words.AsSpan()));

        // The create info holds the address of the words, so they are pinned until the call returns.
        var pinned = GCHandle.Alloc(words, GCHandleType.Pinned);
        try
        {
            Span<byte> info = stackalloc byte[InfoSize];
            var create = new VkWriter(info);
            create.U32(VkEnums.ShaderModuleCreateInfoType);
            create.Pointer(0);
            create.U32(0);
            create.U64((ulong)code.Length);
            create.Pointer(pinned.AddrOfPinnedObject());
            return VkResults.Made(NativeMethods.CreateShaderModule(context.Device, info, out var module), module, "The GPU rejected a shader.");
        }
        finally
        {
            pinned.Free();
        }
    }

    /// <summary>Creates a graphics pipeline that draws a triangle strip of four vertices with premultiplied alpha blending.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="vertex">The vertex shader module.</param>
    /// <param name="fragment">The fragment shader module.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <returns>The pipeline.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the pipeline.</exception>
    public static ulong CreatePipeline(VulkanContext context, ulong vertex, ulong fragment, ulong layout, ulong renderPass)
    {
        // The name is a literal in the assembly's image, so its address never changes.
        var entry = VkWriter.AddressOf("main\0"u8);

        // The driver reads the stages as an array of VkPipelineShaderStageCreateInfo, so they sit one stage size apart.
        Span<byte> stages = stackalloc byte[VulkanPipelineState.StageSize * (int)StageCount];
        VulkanPipelineState.Stage(stages, VkEnums.ShaderStageVertex, vertex, entry);
        VulkanPipelineState.Stage(stages[VulkanPipelineState.StageSize..], VkEnums.ShaderStageFragment, fragment, entry);
        Span<byte> states = stackalloc byte[PartSize * SlotCount];
        VulkanPipelineState.VertexInput(states[(PartSize * VertexInputSlot)..]);
        VulkanPipelineState.InputAssembly(states[(PartSize * AssemblySlot)..]);
        VulkanPipelineState.Viewport(states[(PartSize * ViewportSlot)..]);
        VulkanPipelineState.Rasterization(states[(PartSize * RasterizationSlot)..]);
        VulkanPipelineState.Multisample(states[(PartSize * MultisampleSlot)..]);
        VulkanPipelineState.ColorBlend(states[(PartSize * BlendAttachmentSlot)..], states[(PartSize * BlendSlot)..]);
        return CreateWithState(context, stages, states, layout, renderPass);
    }

    /// <summary>Creates the pipeline from prepared stage and state structures.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="stages">The two shader stage structures.</param>
    /// <param name="states">The seven state structures in the order vertex input, assembly, viewport, rasterization, multisample, blend attachment and blend.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <returns>The pipeline.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the pipeline.</exception>
    private static ulong CreateWithState(VulkanContext context, Span<byte> stages, Span<byte> states, ulong layout, ulong renderPass)
    {
        ReadOnlySpan<uint> dynamicStates = [VkEnums.DynamicViewport, VkEnums.DynamicScissor];
        Span<byte> dynamic = stackalloc byte[PartSize];
        VulkanPipelineState.Dynamic(dynamicStates, dynamic);
        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.GraphicsPipelineCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(StageCount);
        create.Pointer(VkWriter.AddressOf(stages));
        create.Pointer(VkWriter.AddressOf(states[(PartSize * VertexInputSlot)..]));
        create.Pointer(VkWriter.AddressOf(states[(PartSize * AssemblySlot)..]));
        create.Pointer(0);
        create.Pointer(VkWriter.AddressOf(states[(PartSize * ViewportSlot)..]));
        create.Pointer(VkWriter.AddressOf(states[(PartSize * RasterizationSlot)..]));
        create.Pointer(VkWriter.AddressOf(states[(PartSize * MultisampleSlot)..]));
        create.Pointer(0);
        create.Pointer(VkWriter.AddressOf(states[(PartSize * BlendSlot)..]));
        create.Pointer(VkWriter.AddressOf(dynamic));
        create.U64(layout);
        create.U64(renderPass);
        create.U32(0);
        create.U64(0);
        create.I32(NoBasePipeline);
        var result = NativeMethods.CreateGraphicsPipeline(context.Device, info, out var pipeline);
        return VkResults.Made(result, pipeline, "The GPU rejected a pipeline.");
    }
}
