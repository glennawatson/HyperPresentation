// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons;

/// <summary>
/// The names a project bakes icons for: an end point (<c>Linux</c>, <c>Windows</c> or <c>MacOS</c>), which bakes the format its first
/// back end reads, or a render back end by name (<c>Vulkan</c>, <c>Cpu</c>, <c>Direct3D11</c>, <c>Direct3D12</c> or <c>Metal</c>). Back ends
/// that read the same format give the same bake, so Linux's one bake serves both of its back ends, Vulkan and the managed CPU renderer.
/// </summary>
public static class EndPoints
{
    /// <summary>The name of the Linux end point.</summary>
    public static readonly string Linux = "Linux";

    /// <summary>The name of the Windows end point.</summary>
    public static readonly string Windows = "Windows";

    /// <summary>The name of the macOS end point.</summary>
    public static readonly string Apple = "MacOS";

    /// <summary>Finds what a name bakes for.</summary>
    /// <param name="name">An end point's or a framework's name, not case sensitive.</param>
    /// <returns>The framework, or <see cref="BakeTarget.None"/> for a name that is neither.</returns>
    public static BakeTarget TargetOf(string name)
    {
        if (string.Equals(name, Linux, StringComparison.OrdinalIgnoreCase))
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
