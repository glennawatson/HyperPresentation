// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Builds the library's plain values with generated fields and reads every field back.</summary>
public sealed class Direct3DValueFuzzTests
{
    /// <summary>Verifies that <see cref="BufferDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DBufferDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsBufferDescription(BuildBufferDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="InputElementDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DInputElementDescription_ReadsItsFieldsBack()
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

    /// <summary>Verifies that <see cref="MappedSubresource"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DMappedSubresource_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsMappedSubresource(BuildMappedSubresource(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="QueryDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DQueryDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsQueryDescription(BuildQueryDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="RasterizerDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DRasterizerDescription_ReadsItsFieldsBack()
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

    /// <summary>Verifies that <see cref="SamplerDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DSamplerDescription_ReadsItsFieldsBack()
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

    /// <summary>Verifies that <see cref="ScissorRect"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DScissorRect_ReadsItsFieldsBack()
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

    /// <summary>Verifies that <see cref="Texture2DDescription"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DTexture2DDescription_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsTexture2DDescription(BuildTexture2DDescription(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="Viewport"/> from Direct3D reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDirect3DViewport_ReadsItsFieldsBack()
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

    /// <summary>Builds a BufferDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static BufferDescription BuildBufferDescription(FieldValues fields) => new(
        ByteWidth: fields.UInt(),
        Usage: fields.UInt(),
        BindFlags: fields.UInt(),
        CpuAccessFlags: fields.UInt(),
        MiscFlags: fields.UInt(),
        StructureByteStride: fields.UInt());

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

    /// <summary>Builds a MappedSubresource from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static MappedSubresource BuildMappedSubresource(FieldValues fields) => new(
        Data: fields.ULong(),
        RowPitch: fields.UInt(),
        DepthPitch: fields.UInt());

    /// <summary>Builds a QueryDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static QueryDescription BuildQueryDescription(FieldValues fields) => new(
        Query: fields.UInt(),
        MiscFlags: fields.UInt());

    /// <summary>Builds a RasterizerDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static RasterizerDescription BuildRasterizerDescription(FieldValues fields) => new(
        FillMode: fields.UInt(),
        CullMode: fields.UInt(),
        FrontCounterClockwise: fields.Int(),
        DepthBias: fields.Int(),
        DepthBiasClamp: fields.Float(),
        SlopeScaledDepthBias: fields.Float(),
        DepthClipEnable: fields.Int(),
        ScissorEnable: fields.Int(),
        MultisampleEnable: fields.Int(),
        AntialiasedLineEnable: fields.Int());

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

    /// <summary>Builds a Texture2DDescription from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static Texture2DDescription BuildTexture2DDescription(FieldValues fields) => new(
        Width: fields.UInt(),
        Height: fields.UInt(),
        MipLevels: fields.UInt(),
        ArraySize: fields.UInt(),
        Format: fields.UInt(),
        SampleCount: fields.UInt(),
        SampleQuality: fields.UInt(),
        Usage: fields.UInt(),
        BindFlags: fields.UInt(),
        CpuAccessFlags: fields.UInt(),
        MiscFlags: fields.UInt());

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

    /// <summary>Tells whether a BufferDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsBufferDescription(in BufferDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.ByteWidth, fields.UInt()),
        Equals(value.Usage, fields.UInt()),
        Equals(value.BindFlags, fields.UInt()),
        Equals(value.CpuAccessFlags, fields.UInt()),
        Equals(value.MiscFlags, fields.UInt()),
        Equals(value.StructureByteStride, fields.UInt()));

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

    /// <summary>Tells whether a MappedSubresource holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsMappedSubresource(in MappedSubresource value, FieldValues fields) => FieldValues.All(
        Equals(value.Data, fields.ULong()),
        Equals(value.RowPitch, fields.UInt()),
        Equals(value.DepthPitch, fields.UInt()));

    /// <summary>Tells whether a QueryDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsQueryDescription(in QueryDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Query, fields.UInt()),
        Equals(value.MiscFlags, fields.UInt()));

    /// <summary>Tells whether a RasterizerDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsRasterizerDescription(in RasterizerDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.FillMode, fields.UInt()),
        Equals(value.CullMode, fields.UInt()),
        Equals(value.FrontCounterClockwise, fields.Int()),
        Equals(value.DepthBias, fields.Int()),
        Equals(value.DepthBiasClamp, fields.Float()),
        Equals(value.SlopeScaledDepthBias, fields.Float()),
        Equals(value.DepthClipEnable, fields.Int()),
        Equals(value.ScissorEnable, fields.Int()),
        Equals(value.MultisampleEnable, fields.Int()),
        Equals(value.AntialiasedLineEnable, fields.Int()));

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

    /// <summary>Tells whether a Texture2DDescription holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsTexture2DDescription(in Texture2DDescription value, FieldValues fields) => FieldValues.All(
        Equals(value.Width, fields.UInt()),
        Equals(value.Height, fields.UInt()),
        Equals(value.MipLevels, fields.UInt()),
        Equals(value.ArraySize, fields.UInt()),
        Equals(value.Format, fields.UInt()),
        Equals(value.SampleCount, fields.UInt()),
        Equals(value.SampleQuality, fields.UInt()),
        Equals(value.Usage, fields.UInt()),
        Equals(value.BindFlags, fields.UInt()),
        Equals(value.CpuAccessFlags, fields.UInt()),
        Equals(value.MiscFlags, fields.UInt()));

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
