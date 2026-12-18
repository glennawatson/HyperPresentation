// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Testing;
using Direct3DObjectHandle = HyperPresentation.Rendering.Direct3D.Interop.Direct3DObjectHandle;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Builds the library's plain values with generated fields and reads every field back.</summary>
public sealed class Direct3D12ValueFuzzTests
{
    /// <summary>Verifies that <see cref="BlendDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12BlendDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsBlendDescription(BuildBlendDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="CachedPipelineState"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12CachedPipelineState_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsCachedPipelineState(BuildCachedPipelineState(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="CommandQueueDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12CommandQueueDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsCommandQueueDescription(BuildCommandQueueDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="DepthStencilDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12DepthStencilDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsDepthStencilDescription(BuildDepthStencilDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="DepthStencilOperation"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12DepthStencilOperation_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsDepthStencilOperation(BuildDepthStencilOperation(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="DescriptorHeapDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12DescriptorHeapDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsDescriptorHeapDescription(BuildDescriptorHeapDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="Direct3D12TextureCopy"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12Direct3D12TextureCopy_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsDirect3D12TextureCopy(BuildDirect3D12TextureCopy(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="GraphicsPipelineDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12GraphicsPipelineDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsGraphicsPipelineDescription(BuildGraphicsPipelineDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="HeapProperties"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12HeapProperties_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsHeapProperties(BuildHeapProperties(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="InputElementDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12InputElementDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsInputElementDescription(BuildInputElementDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="InputLayoutDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12InputLayoutDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsInputLayoutDescription(BuildInputLayoutDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="MemoryRange"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12MemoryRange_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsMemoryRange(BuildMemoryRange(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="RasterizerDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12RasterizerDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsRasterizerDescription(BuildRasterizerDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="RenderTargetBlend"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12RenderTargetBlend_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsRenderTargetBlend(BuildRenderTargetBlend(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="RenderTargetBlends"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12RenderTargetBlends_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsRenderTargetBlends(BuildRenderTargetBlends(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="RenderTargetFormats"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12RenderTargetFormats_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsRenderTargetFormats(BuildRenderTargetFormats(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ResourceBarrier"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12ResourceBarrier_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsResourceBarrier(BuildResourceBarrier(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ResourceDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12ResourceDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsResourceDescription(BuildResourceDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="SampleDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12SampleDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsSampleDescription(BuildSampleDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="SamplerDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12SamplerDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsSamplerDescription(BuildSamplerDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ScissorRect"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12ScissorRect_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsScissorRect(BuildScissorRect(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ShaderBytecode"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12ShaderBytecode_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsShaderBytecode(BuildShaderBytecode(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="StreamOutputDescription"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12StreamOutputDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsStreamOutputDescription(BuildStreamOutputDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="SwapChainDescription1"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12SwapChainDescription1_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsSwapChainDescription1(BuildSwapChainDescription1(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="TextureCopyLocation"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12TextureCopyLocation_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsTextureCopyLocation(BuildTextureCopyLocation(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="VertexBufferView"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12VertexBufferView_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsVertexBufferView(BuildVertexBufferView(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="Viewport"/> from Direct3D12 reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3D12Viewport_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsViewport(BuildViewport(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Builds a BlendDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static BlendDescription BuildBlendDescription(FieldValues fields) => new(
        AlphaToCoverage: fields.UInt(),
        Independent: fields.UInt(),
        Targets: BuildRenderTargetBlends(fields));

    /// <summary>Builds a CachedPipelineState from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static CachedPipelineState BuildCachedPipelineState(FieldValues fields) => new(
        Blob: fields.ULong(),
        Size: fields.ULong());

    /// <summary>Builds a CommandQueueDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static CommandQueueDescription BuildCommandQueueDescription(FieldValues fields) => new(
        Type: fields.UInt(),
        Priority: fields.Int(),
        Flags: fields.UInt(),
        NodeMask: fields.UInt());

    /// <summary>Builds a DepthStencilDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static DepthStencilDescription BuildDepthStencilDescription(FieldValues fields) => new(
        DepthEnable: fields.UInt(),
        DepthWriteMask: fields.UInt(),
        DepthFunction: fields.UInt(),
        StencilEnable: fields.UInt(),
        StencilReadMask: fields.Byte(),
        StencilWriteMask: fields.Byte(),
        Front: BuildDepthStencilOperation(fields),
        Back: BuildDepthStencilOperation(fields));

    /// <summary>Builds a DepthStencilOperation from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static DepthStencilOperation BuildDepthStencilOperation(FieldValues fields) => new(
        StencilFail: fields.UInt(),
        DepthFail: fields.UInt(),
        Pass: fields.UInt(),
        Function: fields.UInt());

    /// <summary>Builds a DescriptorHeapDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static DescriptorHeapDescription BuildDescriptorHeapDescription(FieldValues fields) => new(
        Type: fields.UInt(),
        Count: fields.UInt(),
        Flags: fields.UInt(),
        NodeMask: fields.UInt());

    /// <summary>Builds a Direct3D12TextureCopy from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static Direct3D12TextureCopy BuildDirect3D12TextureCopy(FieldValues fields) => new(
        Texture: Direct3DObjectHandle.None,
        Width: fields.Int(),
        Height: fields.Int(),
        Stride: fields.Int(),
        IsNew: fields.Bool());

    /// <summary>Builds a GraphicsPipelineDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static GraphicsPipelineDescription BuildGraphicsPipelineDescription(FieldValues fields) => new(
        RootSignature: fields.ULong(),
        Vertex: BuildShaderBytecode(fields),
        Pixel: BuildShaderBytecode(fields),
        Domain: BuildShaderBytecode(fields),
        Hull: BuildShaderBytecode(fields),
        Geometry: BuildShaderBytecode(fields),
        StreamOutput: BuildStreamOutputDescription(fields),
        Blend: BuildBlendDescription(fields),
        SampleMask: fields.UInt(),
        Rasterizer: BuildRasterizerDescription(fields),
        DepthStencil: BuildDepthStencilDescription(fields),
        InputLayout: BuildInputLayoutDescription(fields),
        StripCutValue: fields.UInt(),
        TopologyType: fields.UInt(),
        TargetCount: fields.UInt(),
        TargetFormats: BuildRenderTargetFormats(fields),
        DepthFormat: fields.UInt(),
        Sample: BuildSampleDescription(fields),
        NodeMask: fields.UInt(),
        Cached: BuildCachedPipelineState(fields),
        Flags: fields.UInt());

    /// <summary>Builds a HeapProperties from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static HeapProperties BuildHeapProperties(FieldValues fields) => new(
        Type: fields.UInt(),
        CpuPageProperty: fields.UInt(),
        MemoryPoolPreference: fields.UInt(),
        CreationNodeMask: fields.UInt(),
        VisibleNodeMask: fields.UInt());

    /// <summary>Builds a InputElementDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static InputElementDescription BuildInputElementDescription(FieldValues fields) => new(
        SemanticName: fields.ULong(),
        SemanticIndex: fields.UInt(),
        Format: fields.UInt(),
        InputSlot: fields.UInt(),
        AlignedByteOffset: fields.UInt(),
        InputSlotClass: fields.UInt(),
        InstanceDataStepRate: fields.UInt());

    /// <summary>Builds a InputLayoutDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static InputLayoutDescription BuildInputLayoutDescription(FieldValues fields) => new(
        Elements: fields.ULong(),
        Count: fields.UInt());

    /// <summary>Builds a MemoryRange from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static MemoryRange BuildMemoryRange(FieldValues fields) => new(
        Begin: fields.ULong(),
        End: fields.ULong());

    /// <summary>Builds a RasterizerDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static RasterizerDescription BuildRasterizerDescription(FieldValues fields) => new(
        FillMode: fields.UInt(),
        CullMode: fields.UInt(),
        FrontCounterClockwise: fields.UInt(),
        DepthBias: fields.Int(),
        DepthBiasClamp: fields.Float(),
        SlopeScaledDepthBias: fields.Float(),
        DepthClipEnable: fields.UInt(),
        MultisampleEnable: fields.UInt(),
        AntialiasedLineEnable: fields.UInt(),
        ForcedSampleCount: fields.UInt(),
        ConservativeRaster: fields.UInt());

    /// <summary>Builds a RenderTargetBlend from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static RenderTargetBlend BuildRenderTargetBlend(FieldValues fields) => new(
        BlendEnable: fields.UInt(),
        LogicOpEnable: fields.UInt(),
        Source: fields.UInt(),
        Destination: fields.UInt(),
        Operation: fields.UInt(),
        SourceAlpha: fields.UInt(),
        DestinationAlpha: fields.UInt(),
        OperationAlpha: fields.UInt(),
        LogicOperation: fields.UInt(),
        WriteMask: fields.UInt());

    /// <summary>Builds a RenderTargetBlends from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static RenderTargetBlends BuildRenderTargetBlends(FieldValues fields) => new(
        Target0: BuildRenderTargetBlend(fields),
        Target1: BuildRenderTargetBlend(fields),
        Target2: BuildRenderTargetBlend(fields),
        Target3: BuildRenderTargetBlend(fields),
        Target4: BuildRenderTargetBlend(fields),
        Target5: BuildRenderTargetBlend(fields),
        Target6: BuildRenderTargetBlend(fields),
        Target7: BuildRenderTargetBlend(fields));

    /// <summary>Builds a RenderTargetFormats from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static RenderTargetFormats BuildRenderTargetFormats(FieldValues fields) => new(
        Target0: fields.UInt(),
        Target1: fields.UInt(),
        Target2: fields.UInt(),
        Target3: fields.UInt(),
        Target4: fields.UInt(),
        Target5: fields.UInt(),
        Target6: fields.UInt(),
        Target7: fields.UInt());

    /// <summary>Builds a ResourceBarrier from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ResourceBarrier BuildResourceBarrier(FieldValues fields) => new(
        Type: fields.UInt(),
        Flags: fields.UInt(),
        Resource: fields.ULong(),
        Subresource: fields.UInt(),
        StateBefore: fields.UInt(),
        StateAfter: fields.UInt());

    /// <summary>Builds a ResourceDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ResourceDescription BuildResourceDescription(FieldValues fields) => new(
        Dimension: fields.UInt(),
        Alignment: fields.ULong(),
        Width: fields.ULong(),
        Height: fields.UInt(),
        DepthOrArraySize: unchecked((ushort)fields.UInt()),
        MipLevels: unchecked((ushort)fields.UInt()),
        Format: fields.UInt(),
        SampleCount: fields.UInt(),
        SampleQuality: fields.UInt(),
        Layout: fields.UInt(),
        Flags: fields.UInt());

    /// <summary>Builds a SampleDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static SampleDescription BuildSampleDescription(FieldValues fields) => new(
        Count: fields.UInt(),
        Quality: fields.UInt());

    /// <summary>Builds a SamplerDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static SamplerDescription BuildSamplerDescription(FieldValues fields) => new(
        Filter: fields.UInt(),
        AddressU: fields.UInt(),
        AddressV: fields.UInt(),
        AddressW: fields.UInt(),
        MipLodBias: fields.Float(),
        MaxAnisotropy: fields.UInt(),
        ComparisonFunction: fields.UInt(),
        BorderRed: fields.Float(),
        BorderGreen: fields.Float(),
        BorderBlue: fields.Float(),
        BorderAlpha: fields.Float(),
        MinLod: fields.Float(),
        MaxLod: fields.Float());

    /// <summary>Builds a ScissorRect from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ScissorRect BuildScissorRect(FieldValues fields) => new(
        Left: fields.Int(),
        Top: fields.Int(),
        Right: fields.Int(),
        Bottom: fields.Int());

    /// <summary>Builds a ShaderBytecode from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ShaderBytecode BuildShaderBytecode(FieldValues fields) => new(
        Code: fields.ULong(),
        Length: fields.ULong());

    /// <summary>Builds a StreamOutputDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static StreamOutputDescription BuildStreamOutputDescription(FieldValues fields) => new(
        Declarations: fields.ULong(),
        DeclarationCount: fields.UInt(),
        Strides: fields.ULong(),
        StrideCount: fields.UInt(),
        RasterizedStream: fields.UInt());

    /// <summary>Builds a SwapChainDescription1 from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static SwapChainDescription1 BuildSwapChainDescription1(FieldValues fields) => new(
        Width: fields.UInt(),
        Height: fields.UInt(),
        Format: fields.UInt(),
        Stereo: fields.UInt(),
        SampleCount: fields.UInt(),
        SampleQuality: fields.UInt(),
        BufferUsage: fields.UInt(),
        BufferCount: fields.UInt(),
        Scaling: fields.UInt(),
        SwapEffect: fields.UInt(),
        AlphaMode: fields.UInt(),
        Flags: fields.UInt());

    /// <summary>Builds a TextureCopyLocation from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static TextureCopyLocation BuildTextureCopyLocation(FieldValues fields) => new(
        Resource: fields.ULong(),
        Type: fields.UInt(),
        Offset: fields.ULong(),
        Format: fields.UInt(),
        Width: fields.UInt(),
        Height: fields.UInt(),
        Depth: fields.UInt(),
        RowPitch: fields.UInt());

    /// <summary>Builds a VertexBufferView from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static VertexBufferView BuildVertexBufferView(FieldValues fields) => new(
        Location: fields.ULong(),
        Size: fields.UInt(),
        Stride: fields.UInt());

    /// <summary>Builds a Viewport from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static Viewport BuildViewport(FieldValues fields) => new(
        X: fields.Float(),
        Y: fields.Float(),
        Width: fields.Float(),
        Height: fields.Float(),
        MinDepth: fields.Float(),
        MaxDepth: fields.Float());

    /// <summary>Tells whether a BlendDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsBlendDescription(in BlendDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.AlphaToCoverage, fields.UInt()),
        Equals(value.Independent, fields.UInt()),
        Equals(value.Targets, BuildRenderTargetBlends(fields)));

    /// <summary>Tells whether a CachedPipelineState holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsCachedPipelineState(in CachedPipelineState value, FieldValues fields) => FieldValues.All(
        Equals(value.Blob, fields.ULong()),
        Equals(value.Size, fields.ULong()));

    /// <summary>Tells whether a CommandQueueDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsCommandQueueDescription(in CommandQueueDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Type, fields.UInt()),
        Equals(value.Priority, fields.Int()),
        Equals(value.Flags, fields.UInt()),
        Equals(value.NodeMask, fields.UInt()));

    /// <summary>Tells whether a DepthStencilDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsDepthStencilDescription(in DepthStencilDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.DepthEnable, fields.UInt()),
        Equals(value.DepthWriteMask, fields.UInt()),
        Equals(value.DepthFunction, fields.UInt()),
        Equals(value.StencilEnable, fields.UInt()),
        Equals(value.StencilReadMask, fields.Byte()),
        Equals(value.StencilWriteMask, fields.Byte()),
        Equals(value.Front, BuildDepthStencilOperation(fields)),
        Equals(value.Back, BuildDepthStencilOperation(fields)));

    /// <summary>Tells whether a DepthStencilOperation holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsDepthStencilOperation(in DepthStencilOperation value, FieldValues fields) => FieldValues.All(
        Equals(value.StencilFail, fields.UInt()),
        Equals(value.DepthFail, fields.UInt()),
        Equals(value.Pass, fields.UInt()),
        Equals(value.Function, fields.UInt()));

    /// <summary>Tells whether a DescriptorHeapDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsDescriptorHeapDescription(in DescriptorHeapDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Type, fields.UInt()),
        Equals(value.Count, fields.UInt()),
        Equals(value.Flags, fields.UInt()),
        Equals(value.NodeMask, fields.UInt()));

    /// <summary>Tells whether a Direct3D12TextureCopy holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsDirect3D12TextureCopy(in Direct3D12TextureCopy value, FieldValues fields) => FieldValues.All(
        Equals(value.Texture, Direct3DObjectHandle.None),
        Equals(value.Width, fields.Int()),
        Equals(value.Height, fields.Int()),
        Equals(value.Stride, fields.Int()),
        Equals(value.IsNew, fields.Bool()));

    /// <summary>Tells whether a GraphicsPipelineDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsGraphicsPipelineDescription(in GraphicsPipelineDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.RootSignature, fields.ULong()),
        Equals(value.Vertex, BuildShaderBytecode(fields)),
        Equals(value.Pixel, BuildShaderBytecode(fields)),
        Equals(value.Domain, BuildShaderBytecode(fields)),
        Equals(value.Hull, BuildShaderBytecode(fields)),
        Equals(value.Geometry, BuildShaderBytecode(fields)),
        Equals(value.StreamOutput, BuildStreamOutputDescription(fields)),
        Equals(value.Blend, BuildBlendDescription(fields)),
        Equals(value.SampleMask, fields.UInt()),
        Equals(value.Rasterizer, BuildRasterizerDescription(fields)),
        Equals(value.DepthStencil, BuildDepthStencilDescription(fields)),
        Equals(value.InputLayout, BuildInputLayoutDescription(fields)),
        Equals(value.StripCutValue, fields.UInt()),
        Equals(value.TopologyType, fields.UInt()),
        Equals(value.TargetCount, fields.UInt()),
        Equals(value.TargetFormats, BuildRenderTargetFormats(fields)),
        Equals(value.DepthFormat, fields.UInt()),
        Equals(value.Sample, BuildSampleDescription(fields)),
        Equals(value.NodeMask, fields.UInt()),
        Equals(value.Cached, BuildCachedPipelineState(fields)),
        Equals(value.Flags, fields.UInt()));

    /// <summary>Tells whether a HeapProperties holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsHeapProperties(in HeapProperties value, FieldValues fields) => FieldValues.All(
        Equals(value.Type, fields.UInt()),
        Equals(value.CpuPageProperty, fields.UInt()),
        Equals(value.MemoryPoolPreference, fields.UInt()),
        Equals(value.CreationNodeMask, fields.UInt()),
        Equals(value.VisibleNodeMask, fields.UInt()));

    /// <summary>Tells whether a InputElementDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsInputElementDescription(in InputElementDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.SemanticName, fields.ULong()),
        Equals(value.SemanticIndex, fields.UInt()),
        Equals(value.Format, fields.UInt()),
        Equals(value.InputSlot, fields.UInt()),
        Equals(value.AlignedByteOffset, fields.UInt()),
        Equals(value.InputSlotClass, fields.UInt()),
        Equals(value.InstanceDataStepRate, fields.UInt()));

    /// <summary>Tells whether a InputLayoutDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsInputLayoutDescription(in InputLayoutDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Elements, fields.ULong()),
        Equals(value.Count, fields.UInt()));

    /// <summary>Tells whether a MemoryRange holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsMemoryRange(in MemoryRange value, FieldValues fields) => FieldValues.All(
        Equals(value.Begin, fields.ULong()),
        Equals(value.End, fields.ULong()));

    /// <summary>Tells whether a RasterizerDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsRasterizerDescription(in RasterizerDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.FillMode, fields.UInt()),
        Equals(value.CullMode, fields.UInt()),
        Equals(value.FrontCounterClockwise, fields.UInt()),
        Equals(value.DepthBias, fields.Int()),
        Equals(value.DepthBiasClamp, fields.Float()),
        Equals(value.SlopeScaledDepthBias, fields.Float()),
        Equals(value.DepthClipEnable, fields.UInt()),
        Equals(value.MultisampleEnable, fields.UInt()),
        Equals(value.AntialiasedLineEnable, fields.UInt()),
        Equals(value.ForcedSampleCount, fields.UInt()),
        Equals(value.ConservativeRaster, fields.UInt()));

    /// <summary>Tells whether a RenderTargetBlend holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsRenderTargetBlend(in RenderTargetBlend value, FieldValues fields) => FieldValues.All(
        Equals(value.BlendEnable, fields.UInt()),
        Equals(value.LogicOpEnable, fields.UInt()),
        Equals(value.Source, fields.UInt()),
        Equals(value.Destination, fields.UInt()),
        Equals(value.Operation, fields.UInt()),
        Equals(value.SourceAlpha, fields.UInt()),
        Equals(value.DestinationAlpha, fields.UInt()),
        Equals(value.OperationAlpha, fields.UInt()),
        Equals(value.LogicOperation, fields.UInt()),
        Equals(value.WriteMask, fields.UInt()));

    /// <summary>Tells whether a RenderTargetBlends holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsRenderTargetBlends(in RenderTargetBlends value, FieldValues fields) => FieldValues.All(
        Equals(value.Target0, BuildRenderTargetBlend(fields)),
        Equals(value.Target1, BuildRenderTargetBlend(fields)),
        Equals(value.Target2, BuildRenderTargetBlend(fields)),
        Equals(value.Target3, BuildRenderTargetBlend(fields)),
        Equals(value.Target4, BuildRenderTargetBlend(fields)),
        Equals(value.Target5, BuildRenderTargetBlend(fields)),
        Equals(value.Target6, BuildRenderTargetBlend(fields)),
        Equals(value.Target7, BuildRenderTargetBlend(fields)));

    /// <summary>Tells whether a RenderTargetFormats holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsRenderTargetFormats(in RenderTargetFormats value, FieldValues fields) => FieldValues.All(
        Equals(value.Target0, fields.UInt()),
        Equals(value.Target1, fields.UInt()),
        Equals(value.Target2, fields.UInt()),
        Equals(value.Target3, fields.UInt()),
        Equals(value.Target4, fields.UInt()),
        Equals(value.Target5, fields.UInt()),
        Equals(value.Target6, fields.UInt()),
        Equals(value.Target7, fields.UInt()));

    /// <summary>Tells whether a ResourceBarrier holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsResourceBarrier(in ResourceBarrier value, FieldValues fields) => FieldValues.All(
        Equals(value.Type, fields.UInt()),
        Equals(value.Flags, fields.UInt()),
        Equals(value.Resource, fields.ULong()),
        Equals(value.Subresource, fields.UInt()),
        Equals(value.StateBefore, fields.UInt()),
        Equals(value.StateAfter, fields.UInt()));

    /// <summary>Tells whether a ResourceDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsResourceDescription(in ResourceDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Dimension, fields.UInt()),
        Equals(value.Alignment, fields.ULong()),
        Equals(value.Width, fields.ULong()),
        Equals(value.Height, fields.UInt()),
        Equals(value.DepthOrArraySize, unchecked((ushort)fields.UInt())),
        Equals(value.MipLevels, unchecked((ushort)fields.UInt())),
        Equals(value.Format, fields.UInt()),
        Equals(value.SampleCount, fields.UInt()),
        Equals(value.SampleQuality, fields.UInt()),
        Equals(value.Layout, fields.UInt()),
        Equals(value.Flags, fields.UInt()));

    /// <summary>Tells whether a SampleDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsSampleDescription(in SampleDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Count, fields.UInt()),
        Equals(value.Quality, fields.UInt()));

    /// <summary>Tells whether a SamplerDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsSamplerDescription(in SamplerDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Filter, fields.UInt()),
        Equals(value.AddressU, fields.UInt()),
        Equals(value.AddressV, fields.UInt()),
        Equals(value.AddressW, fields.UInt()),
        Equals(value.MipLodBias, fields.Float()),
        Equals(value.MaxAnisotropy, fields.UInt()),
        Equals(value.ComparisonFunction, fields.UInt()),
        Equals(value.BorderRed, fields.Float()),
        Equals(value.BorderGreen, fields.Float()),
        Equals(value.BorderBlue, fields.Float()),
        Equals(value.BorderAlpha, fields.Float()),
        Equals(value.MinLod, fields.Float()),
        Equals(value.MaxLod, fields.Float()));

    /// <summary>Tells whether a ScissorRect holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsScissorRect(in ScissorRect value, FieldValues fields) => FieldValues.All(
        Equals(value.Left, fields.Int()),
        Equals(value.Top, fields.Int()),
        Equals(value.Right, fields.Int()),
        Equals(value.Bottom, fields.Int()));

    /// <summary>Tells whether a ShaderBytecode holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsShaderBytecode(in ShaderBytecode value, FieldValues fields) => FieldValues.All(
        Equals(value.Code, fields.ULong()),
        Equals(value.Length, fields.ULong()));

    /// <summary>Tells whether a StreamOutputDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsStreamOutputDescription(in StreamOutputDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Declarations, fields.ULong()),
        Equals(value.DeclarationCount, fields.UInt()),
        Equals(value.Strides, fields.ULong()),
        Equals(value.StrideCount, fields.UInt()),
        Equals(value.RasterizedStream, fields.UInt()));

    /// <summary>Tells whether a SwapChainDescription1 holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsSwapChainDescription1(in SwapChainDescription1 value, FieldValues fields) => FieldValues.All(
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.Format, fields.UInt()),
        Equals(value.Stereo, fields.UInt()),
        Equals(value.SampleCount, fields.UInt()),
        Equals(value.SampleQuality, fields.UInt()),
        Equals(value.BufferUsage, fields.UInt()),
        Equals(value.BufferCount, fields.UInt()),
        Equals(value.Scaling, fields.UInt()),
        Equals(value.SwapEffect, fields.UInt()),
        Equals(value.AlphaMode, fields.UInt()),
        Equals(value.Flags, fields.UInt()));

    /// <summary>Tells whether a TextureCopyLocation holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsTextureCopyLocation(in TextureCopyLocation value, FieldValues fields) => FieldValues.All(
        Equals(value.Resource, fields.ULong()),
        Equals(value.Type, fields.UInt()),
        Equals(value.Offset, fields.ULong()),
        Equals(value.Format, fields.UInt()),
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.Depth, fields.UInt()),
        Equals(value.RowPitch, fields.UInt()));

    /// <summary>Tells whether a VertexBufferView holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsVertexBufferView(in VertexBufferView value, FieldValues fields) => FieldValues.All(
        Equals(value.Location, fields.ULong()),
        Equals(value.Size, fields.UInt()),
        Equals(value.Stride, fields.UInt()));

    /// <summary>Tells whether a Viewport holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsViewport(in Viewport value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Float()),
        Equals(value.Y, fields.Float()),
        Equals(value.Width, fields.Float()),
        Equals(value.Height, fields.Float()),
        Equals(value.MinDepth, fields.Float()),
        Equals(value.MaxDepth, fields.Float()));
}
