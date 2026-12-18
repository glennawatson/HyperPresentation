// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>
/// The <c>ID3D11Device</c> interface, which makes the buffers, textures, shaders and states of Direct3D 11. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("DB6F6DDB-AC77-4E88-8253-819DF9BBF140")]
public partial interface ID3D11Device
{
    /// <summary>Makes a buffer.</summary>
    /// <param name="description">The buffer description.</param>
    /// <param name="initialData">The address of the first contents, or 0.</param>
    /// <param name="buffer">Receives the ID3D11Buffer.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateBuffer(in BufferDescription description, nint initialData, out nint buffer);

    /// <summary>Holds the slot of <c>CreateTexture1D</c>. It is never called.</summary>
    void CreateTexture1D();

    /// <summary>Makes a two dimensional texture.</summary>
    /// <param name="description">The texture description.</param>
    /// <param name="initialData">The address of the first contents, or 0.</param>
    /// <param name="texture">Receives the ID3D11Texture2D.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateTexture2D(in Texture2DDescription description, nint initialData, out nint texture);

    /// <summary>Holds the slot of <c>CreateTexture3D</c>. It is never called.</summary>
    void CreateTexture3D();

    /// <summary>Makes a view a shader reads a resource through.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="description">The address of the view description, or 0 for the default view of the whole resource.</param>
    /// <param name="view">Receives the ID3D11ShaderResourceView.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateShaderResourceView(nint resource, nint description, out nint view);

    /// <summary>Holds the slot of <c>CreateUnorderedAccessView</c>. It is never called.</summary>
    void CreateUnorderedAccessView();

    /// <summary>Makes a view a resource is drawn into through.</summary>
    /// <param name="resource">The resource.</param>
    /// <param name="description">The address of the view description, or 0 for the default view of the whole resource.</param>
    /// <param name="view">Receives the ID3D11RenderTargetView.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateRenderTargetView(nint resource, nint description, out nint view);

    /// <summary>Holds the slot of <c>CreateDepthStencilView</c>. It is never called.</summary>
    void CreateDepthStencilView();

    /// <summary>Makes the vertex layout that matches a vertex shader's input.</summary>
    /// <param name="elements">The first of the vertex elements.</param>
    /// <param name="count">The number of elements.</param>
    /// <param name="shader">The first byte of the vertex shader bytecode the layout is checked against.</param>
    /// <param name="shaderLength">The bytecode length.</param>
    /// <param name="layout">Receives the ID3D11InputLayout.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateInputLayout(in InputElementDescription elements, uint count, in byte shader, nuint shaderLength, out nint layout);

    /// <summary>Makes a vertex shader.</summary>
    /// <param name="shader">The first byte of the bytecode.</param>
    /// <param name="shaderLength">The bytecode length.</param>
    /// <param name="classLinkage">The class linkage, or 0.</param>
    /// <param name="vertexShader">Receives the ID3D11VertexShader.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateVertexShader(in byte shader, nuint shaderLength, nint classLinkage, out nint vertexShader);

    /// <summary>Holds the slot of <c>CreateGeometryShader</c>. It is never called.</summary>
    void CreateGeometryShader();

    /// <summary>Holds the slot of <c>CreateGeometryShaderWithStreamOutput</c>. It is never called.</summary>
    void CreateGeometryShaderWithStreamOutput();

    /// <summary>Makes a pixel shader.</summary>
    /// <param name="shader">The first byte of the bytecode.</param>
    /// <param name="shaderLength">The bytecode length.</param>
    /// <param name="classLinkage">The class linkage, or 0.</param>
    /// <param name="pixelShader">Receives the ID3D11PixelShader.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreatePixelShader(in byte shader, nuint shaderLength, nint classLinkage, out nint pixelShader);

    /// <summary>Holds the slot of <c>CreateHullShader</c>. It is never called.</summary>
    void CreateHullShader();

    /// <summary>Holds the slot of <c>CreateDomainShader</c>. It is never called.</summary>
    void CreateDomainShader();

    /// <summary>Holds the slot of <c>CreateComputeShader</c>. It is never called.</summary>
    void CreateComputeShader();

    /// <summary>Holds the slot of <c>CreateClassLinkage</c>. It is never called.</summary>
    void CreateClassLinkage();

    /// <summary>Makes a blend state.</summary>
    /// <param name="description">The first byte of a D3D11_BLEND_DESC.</param>
    /// <param name="state">Receives the ID3D11BlendState.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateBlendState(in byte description, out nint state);

    /// <summary>Holds the slot of <c>CreateDepthStencilState</c>. It is never called.</summary>
    void CreateDepthStencilState();

    /// <summary>Makes a rasteriser state.</summary>
    /// <param name="description">The rasteriser description.</param>
    /// <param name="state">Receives the ID3D11RasterizerState.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateRasterizerState(in RasterizerDescription description, out nint state);

    /// <summary>Makes a sampler state.</summary>
    /// <param name="description">The sampler description.</param>
    /// <param name="state">Receives the ID3D11SamplerState.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateSamplerState(in SamplerDescription description, out nint state);

    /// <summary>Makes a query.</summary>
    /// <param name="description">The query description.</param>
    /// <param name="query">Receives the ID3D11Query.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateQuery(in QueryDescription description, out nint query);

    /// <summary>Holds the slot of <c>CreatePredicate</c>. It is never called.</summary>
    void CreatePredicate();

    /// <summary>Holds the slot of <c>CreateCounter</c>. It is never called.</summary>
    void CreateCounter();

    /// <summary>Holds the slot of <c>CreateDeferredContext</c>. It is never called.</summary>
    void CreateDeferredContext();

    /// <summary>Holds the slot of <c>OpenSharedResource</c>. It is never called.</summary>
    void OpenSharedResource();

    /// <summary>Holds the slot of <c>CheckFormatSupport</c>. It is never called.</summary>
    void CheckFormatSupport();

    /// <summary>Holds the slot of <c>CheckMultisampleQualityLevels</c>. It is never called.</summary>
    void CheckMultisampleQualityLevels();

    /// <summary>Holds the slot of <c>CheckCounterInfo</c>. It is never called.</summary>
    void CheckCounterInfo();

    /// <summary>Holds the slot of <c>CheckCounter</c>. It is never called.</summary>
    void CheckCounter();

    /// <summary>Holds the slot of <c>CheckFeatureSupport</c>. It is never called.</summary>
    void CheckFeatureSupport();

    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Holds the slot of <c>GetFeatureLevel</c>. It is never called.</summary>
    void GetFeatureLevel();

    /// <summary>Holds the slot of <c>GetCreationFlags</c>. It is never called.</summary>
    void GetCreationFlags();

    /// <summary>Holds the slot of <c>GetDeviceRemovedReason</c>. It is never called.</summary>
    void GetDeviceRemovedReason();

    /// <summary>Holds the slot of <c>GetImmediateContext</c>. It is never called.</summary>
    void GetImmediateContext();

    /// <summary>Holds the slot of <c>SetExceptionMode</c>. It is never called.</summary>
    void SetExceptionMode();

    /// <summary>Holds the slot of <c>GetExceptionMode</c>. It is never called.</summary>
    void GetExceptionMode();
}
