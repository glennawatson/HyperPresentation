// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Writes the fixed function state structures of the compositor's graphics pipelines.</summary>
public static class VulkanPipelineState
{
    /// <summary>The size of each structure buffer. Internal: a native layout size that, as a public const, would be copied into callers.</summary>
    internal const int PartSize = 80;

    /// <summary>The size of one VkPipelineShaderStageCreateInfo in bytes, the distance between stages in the array the driver reads. Internal: a native layout size.</summary>
    internal const int StageSize = 48;

    /// <summary>The number of dynamic states: the viewport and the scissor. Internal: a native layout count.</summary>
    internal const uint DynamicStateCount = 2;

    /// <summary>The number of rasterization fields the compositor leaves at zero.</summary>
    private const int UnusedRasterizationFields = 6;

    /// <summary>Writes a shader stage structure.</summary>
    /// <param name="target">The buffer, one stage size long. The stages sit next to each other in an array, so the writer must not clear past one stage.</param>
    /// <param name="stage">The stage bit.</param>
    /// <param name="module">The shader module.</param>
    /// <param name="entry">The address of the null terminated entry point name, which must stay valid until the pipeline is made.</param>
    public static void Stage(Span<byte> target, uint stage, ulong module, nint entry)
    {
        var writer = new VkWriter(target[..StageSize]);
        writer.U32(VkEnums.PipelineShaderStageType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(stage);
        writer.U64(module);
        writer.Pointer(entry);
        writer.Pointer(0);
    }

    /// <summary>Writes the vertex input state: none, because the vertex shader makes the quad from the vertex index.</summary>
    /// <param name="target">The buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void VertexInput(Span<byte> target) => TwoArrays(target, VkEnums.PipelineVertexInputType, 0);

    /// <summary>Writes the input assembly state: a triangle strip.</summary>
    /// <param name="target">The buffer.</param>
    public static void InputAssembly(Span<byte> target)
    {
        var writer = new VkWriter(target[..PartSize]);
        writer.U32(VkEnums.PipelineInputAssemblyType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(VkEnums.TopologyTriangleStrip);
        writer.U32(0);
    }

    /// <summary>Writes the viewport state: one viewport and one scissor, both set when the commands are recorded.</summary>
    /// <param name="target">The buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Viewport(Span<byte> target) => TwoArrays(target, VkEnums.PipelineViewportType, 1);

    /// <summary>Writes the rasterization state: filled triangles with no culling.</summary>
    /// <param name="target">The buffer.</param>
    public static void Rasterization(Span<byte> target)
    {
        var writer = new VkWriter(target[..PartSize]);
        writer.U32(VkEnums.PipelineRasterizationType);
        writer.Pointer(0);
        writer.U32(0);

        // Depth clamp, discard, polygon mode, cull mode, front face and depth bias are all off or zero.
        for (var i = 0; i < UnusedRasterizationFields; i++)
        {
            writer.U32(0);
        }

        writer.F32(0);
        writer.F32(0);
        writer.F32(0);
        writer.F32(1);
    }

    /// <summary>Writes the multisample state: one sample per pixel.</summary>
    /// <param name="target">The buffer.</param>
    public static void Multisample(Span<byte> target)
    {
        var writer = new VkWriter(target[..PartSize]);
        writer.U32(VkEnums.PipelineMultisampleType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(1);
        writer.U32(0);
        writer.F32(0);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(0);
    }

    /// <summary>Writes the colour blend state: premultiplied alpha on the one colour attachment.</summary>
    /// <param name="attachment">The buffer for the attachment state, which must stay where it is until the pipeline is made.</param>
    /// <param name="target">The buffer for the blend state, which points at the attachment.</param>
    public static void ColorBlend(Span<byte> attachment, Span<byte> target)
    {
        var state = new VkWriter(attachment[..PartSize]);
        state.U32(1);
        state.U32(VkEnums.BlendOne);
        state.U32(VkEnums.BlendOneMinusSourceAlpha);
        state.U32(0);
        state.U32(VkEnums.BlendOne);
        state.U32(VkEnums.BlendOneMinusSourceAlpha);
        state.U32(0);
        state.U32(VkEnums.ColorWriteAll);

        var writer = new VkWriter(target[..PartSize]);
        writer.U32(VkEnums.PipelineColorBlendType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(0);
        writer.U32(0);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(attachment));
    }

    /// <summary>Writes the dynamic state: the viewport and scissor change with the frame size.</summary>
    /// <param name="states">The two dynamic state ids, which must stay where they are until the pipeline is made.</param>
    /// <param name="target">The buffer.</param>
    public static void Dynamic(ReadOnlySpan<uint> states, Span<byte> target)
    {
        var writer = new VkWriter(target[..PartSize]);
        writer.U32(VkEnums.PipelineDynamicStateType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(DynamicStateCount);
        writer.Pointer(VkWriter.AddressOf(states));
    }

    /// <summary>
    /// Writes a state structure made of a type, an empty chain and flags, then two counted arrays whose entries are set when the
    /// commands are recorded, so both array pointers stay null.
    /// </summary>
    /// <param name="target">The buffer.</param>
    /// <param name="type">The structure type.</param>
    /// <param name="count">The count of each array.</param>
    private static void TwoArrays(Span<byte> target, uint type, uint count)
    {
        var writer = new VkWriter(target[..PartSize]);
        writer.U32(type);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(count);
        writer.Pointer(0);
        writer.U32(count);
        writer.Pointer(0);
    }
}
