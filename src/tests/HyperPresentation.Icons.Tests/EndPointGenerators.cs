// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias LinuxGenerator;
extern alias MacOSGenerator;
extern alias SharedGenerator;
extern alias WindowsGenerator;

using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>Makes the generator of each end point, which each package ships in its own assembly.</summary>
internal static class EndPointGenerators
{
    /// <summary>Makes the generator of a library several end points share.</summary>
    /// <returns>The generator.</returns>
    internal static IIncrementalGenerator Shared() => new SharedGenerator::HyperPresentation.Icons.Baking.Generator.SharedIconGenerator();

    /// <summary>Makes the generator of an end point.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>The generator.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The format has no end point.</exception>
    internal static IIncrementalGenerator For(BakeTarget target) => target switch
    {
        BakeTarget.Vulkan => new LinuxGenerator::HyperPresentation.Platform.Linux.Generator.LinuxIconGenerator(),
        BakeTarget.Direct3D12 => new WindowsGenerator::HyperPresentation.Platform.Windows.Generator.WindowsIconGenerator(),
        BakeTarget.Metal => new MacOSGenerator::HyperPresentation.Platform.MacOS.Generator.MacOSIconGenerator(),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, "There is no end point for this format."),
    };
}
