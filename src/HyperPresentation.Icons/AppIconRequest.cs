// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What the build asks of the bake of an app's icon.</summary>
/// <param name="Source">The path of the declared source: an SVG, an SVGZ or a picture.</param>
/// <param name="EndPoint">The end point's name.</param>
/// <param name="OutputDirectory">The folder to write in.</param>
/// <param name="ApplicationId">The app's id, which names the installed files.</param>
/// <param name="ApplicationName">The name people see in a desktop's menu.</param>
/// <param name="Program">The program a desktop entry starts: a name on the path or a full path.</param>
[DebuggerDisplay("AppIconRequest {EndPoint}: {Source}")]
public sealed record AppIconRequest(string Source, string EndPoint, string OutputDirectory, string ApplicationId, string ApplicationName, string Program)
{
    /// <summary>Gets or initializes a value indicating whether a Linux bake writes a desktop entry too. A build that writes a fuller one turns it off.</summary>
    public bool WritesEntry { get; init; } = true;
}
