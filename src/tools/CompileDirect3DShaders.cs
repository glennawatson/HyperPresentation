#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property AllowUnsafeBlocks=true
#:property PublishAot=false
#:include Shared/NativeMethods.cs

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Compiles the Direct3D compositor shaders with the HLSL compiler that ships with Windows and writes them as byte tables,
// so the app needs no shader compiler at run time. Run on Windows after changing the HLSL below:
//   dotnet run --file src/tools/CompileDirect3DShaders.cs -- src/HyperPresentation.Rendering.Direct3D/Direct3DShaderCode.cs

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Scripts;

const string VertexSource = """
    cbuffer Frame : register(b0)
    {
        float2 scale;
        float2 unused;
    };

    struct Input
    {
        float2 position : POSITION;
        float2 uv : TEXCOORD0;
        float4 color : COLOR0;
    };

    struct Output
    {
        float4 position : SV_Position;
        float2 uv : TEXCOORD0;
        float4 color : COLOR0;
    };

    Output main(Input input)
    {
        Output output;
        output.position = float4((input.position.x * scale.x) - 1.0, 1.0 - (input.position.y * scale.y), 0.0, 1.0);
        output.uv = input.uv;
        output.color = input.color;
        return output;
    }
    """;

const string PixelSource = """
    Texture2D tile : register(t0);
    SamplerState tileSampler : register(s0);

    struct Input
    {
        float4 position : SV_Position;
        float2 uv : TEXCOORD0;
        float4 color : COLOR0;
    };

    float4 main(Input input) : SV_Target
    {
        return tile.Sample(tileSampler, input.uv) * input.color;
    }
    """;

const int BytesPerLine = 16;

const uint OptimizationLevel3 = 1 << 15;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: CompileDirect3DShaders <output .cs file>");
    return 1;
}

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("The HLSL compiler ships with Windows, so this tool runs on Windows.");
    return 1;
}

var vertex = Compile(VertexSource, "vs_4_0");

var pixel = Compile(PixelSource, "ps_4_0");

var vertexTable = Table("Vertex", "Gets the vertex shader: turns a position in pixels into clip space and passes the texture coordinate and colour on.", vertex);

var pixelTable = Table("Pixel", "Gets the pixel shader: the tile's colour multiplied by the vertex colour.", pixel);

var text = $$"""
    // Copyright (c) Glenn Watson and Contributors. All rights reserved.
    // Glenn Watson and Contributors licenses this file to you under the MIT license.
    // See the LICENSE file in the project root for full license information.

    namespace HyperPresentation.Rendering.Direct3D;

    /// <summary>The compositor's shaders as Direct3D bytecode, compiled once from the HLSL in src/tools/CompileDirect3DShaders.cs, so no shader compiler is needed at run time.</summary>
    internal static class Direct3DShaderCode
    {
    {{vertexTable}}
    {{pixelTable}}}

    """;

await File.WriteAllTextAsync(args[0], text.ReplaceLineEndings("\n"));

Console.WriteLine($"vertex {vertex.Length} bytes, pixel {pixel.Length} bytes -> {args[0]}");

return 0;

static string Table(string name, string summary, byte[] code)
{
    var lines = new List<string>((code.Length / BytesPerLine) + 1);
    for (var start = 0; start < code.Length; start += BytesPerLine)
    {
        var row = code.AsSpan(start, Math.Min(BytesPerLine, code.Length - start)).ToArray();
        lines.Add($"        {string.Join(' ', Array.ConvertAll(row, static value => string.Create(CultureInfo.InvariantCulture, $"0x{value:X2},")))}");
    }

    return $"""
        /// <summary>{summary}</summary>
        internal static ReadOnlySpan<byte> {name} =>
        [
    {string.Join('\n', lines)}
        ];

    """;
}

static unsafe byte[] Compile(string source, string target)
{
    var bytes = Encoding.ASCII.GetBytes(source);
    var entry = "main\0"u8;
    var profile = Encoding.ASCII.GetBytes($"{target}\0");
    void* code = null;
    void* errors = null;
    int result;
    fixed (byte* sourcePointer = bytes)
    {
        fixed (byte* entryPointer = entry)
        {
            fixed (byte* profilePointer = profile)
            {
                result = NativeMethods.D3DCompile(sourcePointer, (nuint)bytes.Length, null, null, null, entryPointer, profilePointer, OptimizationLevel3, 0, &code, &errors);
            }
        }
    }

    if (result < 0)
    {
        var message = errors is null ? "no message" : Marshal.PtrToStringAnsi((nint)NativeMethods.BlobPointer(errors));
        throw new InvalidOperationException($"The {target} shader did not compile: {message}");
    }

    var compiled = new ReadOnlySpan<byte>(NativeMethods.BlobPointer(code), (int)NativeMethods.BlobSize(code)).ToArray();
    NativeMethods.BlobRelease(code);
    NativeMethods.BlobRelease(errors);
    return compiled;
}
