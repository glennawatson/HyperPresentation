// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.Build.Framework;
using BuildTask = Microsoft.Build.Utilities.Task;

namespace HyperPresentation.Icons;

/// <summary>
/// The MSBuild task that writes the icon files a system asks of an app from the one source the project declares. It derives from the
/// MSBuild <see cref="BuildTask"/> because MSBuild runs tasks by that type.
/// </summary>
[DebuggerDisplay("BakeAppIconTask: {EndPoint}")]
public sealed class BakeAppIconTask : BuildTask
{
    /// <summary>Gets or sets the source of the icon.</summary>
    [Required]
    public string Source { get; set; } = string.Empty;

    /// <summary>Gets or sets the end point the project is built as: Linux, Windows, MacOS or Browser.</summary>
    [Required]
    public string EndPoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder the files are written in.</summary>
    [Required]
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the app's id, which names the installed files.</summary>
    [Required]
    public string ApplicationId { get; set; } = string.Empty;

    /// <summary>Gets or sets the name people see in a desktop's menu.</summary>
    [Required]
    public string ApplicationName { get; set; } = string.Empty;

    /// <summary>Gets or sets the program a desktop entry starts.</summary>
    [Required]
    public string Program { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether a Linux bake leaves the desktop entry to the app's description.</summary>
    public bool WithoutEntry { get; set; }

    /// <summary>Gets or sets the file to embed in the assembly, with the name it is read by as its <c>LogicalName</c>.</summary>
    [Output]
    public ITaskItem[] Resources { get; set; } = [];

    /// <summary>Gets or sets the folder whose files go beside the built program, or empty.</summary>
    [Output]
    public string InstallDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder whose files go in a page's web root, or empty.</summary>
    [Output]
    public string WebDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the icon the compiler puts in a Windows executable, or empty.</summary>
    [Output]
    public string ApplicationIcon { get; set; } = string.Empty;

    /// <summary>Tells whether a failure is the icon's, to be logged, rather than the build's own stopping.</summary>
    /// <param name="problem">The failure.</param>
    /// <returns><see langword="true"/> when the task logs it.</returns>
    public static bool IsReported(Exception problem) => problem is not (OperationCanceledException or OutOfMemoryException);

    /// <inheritdoc/>
    public override bool Execute()
    {
        try
        {
            var files = AppIconBake.Run(new(Source, EndPoint, OutputDirectory, ApplicationId, ApplicationName, Program) { WritesEntry = !WithoutEntry }, CancellationToken.None);
            ApplicationIcon = files.ApplicationIcon;
            InstallDirectory = files.InstallDirectory;
            WebDirectory = files.WebDirectory;
            if (files.Resource.Length > 0)
            {
                var resource = new Microsoft.Build.Utilities.TaskItem(files.Resource);
                resource.SetMetadata("LogicalName", files.ResourceName);
                Resources = [resource];
            }

            return true;
        }
        catch (Exception problem) when (IsReported(problem))
        {
            // Every codec refuses a file it cannot read in its own way, so any failure is reported at the property that names the file.
            Log.LogError("The app icon {0}: {1}", Source, problem.GetBaseException().Message);
            return false;
        }
    }
}
