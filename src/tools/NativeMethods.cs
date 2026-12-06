// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Scripts;

/// <summary>The HLSL compiler that ships with Windows, and the ID3DBlob calls that read its output.</summary>
internal static unsafe partial class NativeMethods
{
    /// <summary>Compiles HLSL source to Direct3D bytecode.</summary>
    /// <param name="source">The source text.</param>
    /// <param name="sourceLength">The length of the source in bytes.</param>
    /// <param name="sourceName">The name used in error messages, or null.</param>
    /// <param name="defines">The macro definitions, or null.</param>
    /// <param name="include">The include handler, or null.</param>
    /// <param name="entryPoint">The entry point function name.</param>
    /// <param name="target">The shader profile, such as vs_4_0.</param>
    /// <param name="flags1">The compile options.</param>
    /// <param name="flags2">The effect options.</param>
    /// <param name="code">Receives the compiled code blob.</param>
    /// <param name="errors">Receives the error message blob.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("d3dcompiler_47", EntryPoint = "D3DCompile")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int D3DCompile(
        byte* source,
        nuint sourceLength,
        byte* sourceName,
        void* defines,
        void* include,
        byte* entryPoint,
        byte* target,
        uint flags1,
        uint flags2,
        void** code,
        void** errors);

    /// <summary>Gets the start of a blob's bytes through ID3DBlob::GetBufferPointer, the fourth slot of its vtable.</summary>
    /// <param name="blob">The blob.</param>
    /// <returns>The pointer to the bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void* BlobPointer(void* blob) => ((delegate* unmanaged[Stdcall]<void*, void*>)(*(void***)blob)[3])(blob);

    /// <summary>Gets a blob's length through ID3DBlob::GetBufferSize, the fifth slot of its vtable.</summary>
    /// <param name="blob">The blob.</param>
    /// <returns>The length in bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nuint BlobSize(void* blob) => ((delegate* unmanaged[Stdcall]<void*, nuint>)(*(void***)blob)[4])(blob);

    /// <summary>Releases a blob through IUnknown::Release, the third slot of its vtable.</summary>
    /// <param name="blob">The blob, or null.</param>
    internal static void BlobRelease(void* blob)
    {
        if (blob is not null)
        {
            _ = ((delegate* unmanaged[Stdcall]<void*, uint>)(*(void***)blob)[2])(blob);
        }
    }
}
