// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the names a project bakes icons for: the end points, and the graphics frameworks that read their formats.</summary>
public sealed class EndPointsTests
{
    /// <summary>Verifies that each end point's name gives its first back end whatever its case, and a back end's name gives that back end.</summary>
    /// <param name="name">The name.</param>
    /// <param name="target">The framework.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Linux", BakeTarget.Vulkan)]
    [Arguments("linux", BakeTarget.Vulkan)]
    [Arguments("Windows", BakeTarget.Direct3D12)]
    [Arguments("WINDOWS", BakeTarget.Direct3D12)]
    [Arguments("MacOS", BakeTarget.Metal)]
    [Arguments("macos", BakeTarget.Metal)]
    [Arguments("Browser", BakeTarget.Vulkan)]
    [Arguments("BROWSER", BakeTarget.Vulkan)]
    [Arguments("Vulkan", BakeTarget.Vulkan)]
    [Arguments("Cpu", BakeTarget.Cpu)]
    [Arguments("Direct3D11", BakeTarget.Direct3D11)]
    [Arguments("Direct3D12", BakeTarget.Direct3D12)]
    [Arguments("Metal", BakeTarget.Metal)]
    [Arguments("", BakeTarget.None)]
    [Arguments("None", BakeTarget.None)]
    [Arguments("4", BakeTarget.None)]
    [Arguments("Plan9", BakeTarget.None)]
    public async Task TargetOf_FindsTheFramework(string name, BakeTarget target) => await Assert.That(EndPoints.TargetOf(name)).IsEqualTo(target);

    /// <summary>Verifies that the name of a back end is the end point whose format it reads: Vulkan and the CPU back end are both Linux's, so they share one bake.</summary>
    /// <param name="target">The framework.</param>
    /// <param name="name">The end point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.Vulkan, "Linux")]
    [Arguments(BakeTarget.Cpu, "Linux")]
    [Arguments(BakeTarget.Direct3D11, "Linux")]
    [Arguments(BakeTarget.Direct3D12, "Windows")]
    [Arguments(BakeTarget.Metal, "MacOS")]
    [Arguments(BakeTarget.None, "")]
    public async Task NameOf_IsTheEndPointOfTheFormat(BakeTarget target, string name) => await Assert.That(EndPoints.NameOf(target)).IsEqualTo(name);

    /// <summary>Verifies that a browser is known by its own name alone, whatever its case: it shares Linux's bake but is not Linux.</summary>
    /// <param name="name">The name.</param>
    /// <param name="browser">Whether it names a browser.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Browser", true)]
    [Arguments("browser", true)]
    [Arguments("Linux", false)]
    [Arguments("Vulkan", false)]
    [Arguments("", false)]
    public async Task IsBrowser_IsTheBrowsersNameAlone(string name, bool browser) => await Assert.That(EndPoints.IsBrowser(name)).IsEqualTo(browser);

    /// <summary>Fuzzes the names: any text is a framework or not, and what is found is a framework whose name or end point the text is.</summary>
    [Test]
    [Category("Fuzz")]
    public void TargetOf_AnyName_IsAFrameworkOrNone() =>
        Gen.String.Sample(
            static name =>
            {
                var target = EndPoints.TargetOf(name);
                var named = string.Equals(target.ToString(), name, StringComparison.OrdinalIgnoreCase) || string.Equals(EndPoints.NameOf(target), name, StringComparison.OrdinalIgnoreCase);
                if (target != BakeTarget.None && !named && !EndPoints.IsBrowser(name))
                {
                    throw new InvalidOperationException("The text found a framework it does not name.");
                }
            },
            iter: FuzzCounts.Iterations);
}
