// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons;

/// <summary>
/// The names a project bakes icons for: an end point (<c>Linux</c>, <c>Windows</c>, <c>MacOS</c> or <c>Browser</c>), which bakes the
/// format its first back end reads, or a render back end by name (<c>Vulkan</c>, <c>Cpu</c>, <c>Direct3D11</c>, <c>Direct3D12</c> or
/// <c>Metal</c>). Back ends that read the same format give the same bake, so Linux's one bake serves both of its back ends, Vulkan and
/// the managed CPU renderer, and a browser's WebGPU and WebGL 2 back ends read that same bake.
/// </summary>
public static class EndPoints
{
    /// <summary>The name of the Linux end point.</summary>
    public static readonly string Linux = "Linux";

    /// <summary>The name of the Windows end point.</summary>
    public static readonly string Windows = "Windows";

    /// <summary>The name of the macOS end point.</summary>
    public static readonly string Apple = "MacOS";

    /// <summary>The name of the browser end point, a page that runs the program as WebAssembly.</summary>
    public static readonly string Browser = "Browser";

    /// <summary>Tells whether a name is the browser end point's, which shares its layout icons' bake with Linux but has app files of its own.</summary>
    /// <param name="name">An end point's or a framework's name, not case sensitive.</param>
    /// <returns><see langword="true"/> for the browser end point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsBrowser(string name) => string.Equals(name, Browser, StringComparison.OrdinalIgnoreCase);

    /// <summary>Finds what a name bakes for.</summary>
    /// <param name="name">An end point's or a framework's name, not case sensitive.</param>
    /// <returns>The framework, or <see cref="BakeTarget.None"/> for a name that is neither.</returns>
    public static BakeTarget TargetOf(string name)
    {
        // A browser's back ends read the packed format, which is the one named for Vulkan.
        if (string.Equals(name, Linux, StringComparison.OrdinalIgnoreCase) || IsBrowser(name))
        {
            return BakeTarget.Vulkan;
        }

        if (string.Equals(name, Windows, StringComparison.OrdinalIgnoreCase))
        {
            return BakeTarget.Direct3D12;
        }

        if (string.Equals(name, Apple, StringComparison.OrdinalIgnoreCase))
        {
            return BakeTarget.Metal;
        }

        // A number is not a back end's name, though the enumeration would read it as one.
        var isName = name.Length > 0 && char.IsLetter(name[0]);
        return isName && Enum.TryParse<BakeTarget>(name, ignoreCase: true, out var framework) ? framework : BakeTarget.None;
    }

    /// <summary>Finds the end point whose format a framework reads, which names the bake of that format.</summary>
    /// <param name="target">The framework.</param>
    /// <returns>The end point's name, or empty for <see cref="BakeTarget.None"/>.</returns>
    public static string NameOf(BakeTarget target) => BakedLayout.FormatOf(target) switch
    {
        BakeTarget.Vulkan => Linux,
        BakeTarget.Direct3D12 => Windows,
        BakeTarget.Metal => Apple,
        _ => string.Empty,
    };
}
