// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What applies on Windows only.</summary>
[DebuggerDisplay("AppWindowsSettings: {DpiAwareness} {ExecutionLevel}")]
public sealed class AppWindowsSettings
{
    /// <summary>Gets or sets the name used in place of <see cref="AppDescription.Name"/>, or empty.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether paths longer than 260 characters are asked for.</summary>
    public bool LongPaths { get; init; } = true;

    /// <summary>Gets or sets how the app sizes itself on screens: <c>perMonitorV2</c>, <c>system</c> or <c>unaware</c>.</summary>
    public string DpiAwareness { get; init; } = "perMonitorV2";

    /// <summary>Gets or sets the rights asked for: <c>asInvoker</c>, <c>highestAvailable</c> or <c>requireAdministrator</c>.</summary>
    public string ExecutionLevel { get; init; } = "asInvoker";
}
