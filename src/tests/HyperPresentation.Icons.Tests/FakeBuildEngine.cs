// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics;
using Microsoft.Build.Framework;

namespace HyperPresentation.Icons.Tests;

/// <summary>An MSBuild engine that keeps the errors a task logs, for tests that run a task without MSBuild.</summary>
[DebuggerDisplay("FakeBuildEngine: {Errors.Count} errors")]
internal sealed class FakeBuildEngine : IBuildEngine
{
    /// <inheritdoc/>
    public bool ContinueOnError => false;

    /// <inheritdoc/>
    public int LineNumberOfTaskNode => 0;

    /// <inheritdoc/>
    public int ColumnNumberOfTaskNode => 0;

    /// <inheritdoc/>
    public string ProjectFileOfTaskNode => string.Empty;

    /// <summary>Gets the errors the task logged.</summary>
    internal List<string> Errors { get; } = [];

    /// <summary>Gets the warnings the task logged.</summary>
    internal List<string> Warnings { get; } = [];

    /// <inheritdoc/>
    public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs) => true;

    /// <inheritdoc/>
    public void LogCustomEvent(CustomBuildEventArgs e)
    {
        // A task that runs without MSBuild has no log to put it in.
    }

    /// <inheritdoc/>
    public void LogErrorEvent(BuildErrorEventArgs e) => Errors.Add(e.Message ?? string.Empty);

    /// <inheritdoc/>
    public void LogMessageEvent(BuildMessageEventArgs e)
    {
        // A task that runs without MSBuild has no log to put it in.
    }

    /// <inheritdoc/>
    public void LogWarningEvent(BuildWarningEventArgs e) => Warnings.Add(e.Message ?? string.Empty);
}
