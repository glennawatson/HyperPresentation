// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using BuildTask = Microsoft.Build.Utilities.Task;

namespace HyperPresentation.Icons;

/// <summary>
/// The MSBuild task that bakes the icons of a project's layouts for its end point before the compiler runs. It decodes pictures, which a
/// source generator cannot do, and hands the result to the generator as manifest files. What is wrong with an icon is not reported here
/// but in the manifest, so that the generator fails the build with an error at the place in the layout. It derives from the MSBuild
/// <see cref="BuildTask"/> because MSBuild runs tasks by that type.
/// </summary>
[DebuggerDisplay("BakeIconsTask: {EndPoint}")]
public sealed class BakeIconsTask : BuildTask
{
    /// <summary>Gets or sets the layout files of the project.</summary>
    [Required]
    public ITaskItem[] Layouts { get; set; } = [];

    /// <summary>Gets or sets the end point the project is built as: Linux, Windows or MacOS.</summary>
    [Required]
    public string EndPoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the folder the manifests are written in.</summary>
    [Required]
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>Gets or sets the manifests the task wrote, which the project hands to the generator as additional files.</summary>
    [Output]
    public ITaskItem[] Manifests { get; set; } = [];

    /// <summary>Gets or sets the baked icons the task wrote, one file each, which the project embeds in its assembly as resources.</summary>
    [Output]
    public ITaskItem[] Blobs { get; set; } = [];

    /// <inheritdoc/>
    public override bool Execute()
    {
        var paths = new string[Layouts.Length];
        for (var i = 0; i < paths.Length; i++)
        {
            paths[i] = Layouts[i].GetMetadata("FullPath");
        }

        // Frameworks that read the same format share one folder, so baking for the CPU back end and for Vulkan writes the same files once.
        var target = EndPoints.TargetOf(EndPoint);
        var directory = target == BakeTarget.None ? OutputDirectory : Path.Combine(OutputDirectory, EndPoints.NameOf(target));
        try
        {
            var written = IconBakeRun.Run(paths, EndPoint, directory, CancellationToken.None);
            var items = new ITaskItem[written.Length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new TaskItem(written[i]);
            }

            Manifests = items;
            var blobs = Directory.GetFiles(directory, "*.hpic");
            var blobItems = new ITaskItem[blobs.Length];
            for (var i = 0; i < blobItems.Length; i++)
            {
                blobItems[i] = new TaskItem(blobs[i]);
            }

            Blobs = blobItems;
            return true;
        }
        catch (ArgumentException problem)
        {
            Log.LogError("HyperPresentationEndPoint: {0}", problem.Message);
            return false;
        }
    }
}
