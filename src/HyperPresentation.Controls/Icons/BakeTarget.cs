// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// The render back end an icon is baked for. A back end reads the baked format that suits its uploads: Vulkan, Direct3D 11 and the CPU
/// renderer share one with rows packed to four bytes, and Direct3D 12 and Metal each have their own padded rows. Each loader reads only the
/// format of its own back end, and <see cref="BakedLayout.FormatOf"/> says which that is. Linux is not one target: it is a system that runs
/// Vulkan or, when Vulkan cannot be used, the managed CPU back end, and the one bake for Linux is the packed format both read.
/// </summary>
public enum BakeTarget
{
    /// <summary>No framework; no icon is baked for it.</summary>
    None = 0,

    /// <summary>Vulkan, on Linux and Windows: pixels are copied through a staging buffer, so rows need only four byte alignment. The packed format.</summary>
    Vulkan = 1,

    /// <summary>Direct3D 12 on Windows: rows are padded to the 256 byte pitch an upload to a texture needs, so a level is uploaded as it is.</summary>
    Direct3D12 = 2,

    /// <summary>Metal on Apple macOS: rows are padded to 16 bytes, the alignment the texture copies of Apple GPUs read fastest.</summary>
    Metal = 3,

    /// <summary>Direct3D 11 on Windows: an upload takes any row pitch, so it reads the packed format.</summary>
    Direct3D11 = 4,

    /// <summary>The managed CPU renderer, which works everywhere and is where Linux falls back when Vulkan cannot be used: it reads rows as the table gives them, so it reads the packed one.</summary>
    Cpu = 5,
}
