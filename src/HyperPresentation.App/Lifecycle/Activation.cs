// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Lifecycle;

/// <summary>What a launch of the app asks of it: the files and links to open, from the arguments it was started with.</summary>
/// <param name="Arguments">Every argument, as given.</param>
/// <param name="Files">The full paths of the files to open.</param>
/// <param name="Links">The links to open whose scheme the app claims.</param>
/// <param name="IsSecondLaunch">Whether another launch handed this to the running app.</param>
[DebuggerDisplay("Activation: {Files.Count} files, {Links.Count} links")]
public sealed record Activation(IReadOnlyList<string> Arguments, IReadOnlyList<string> Files, IReadOnlyList<string> Links, bool IsSecondLaunch)
{
    /// <summary>
    /// Reads a launch's arguments. An argument starting with one of the app's schemes and a colon is a link. A <c>file:</c> URI, or any
    /// argument that does not start with <c>-</c> and is no link, is a file.
    /// </summary>
    /// <param name="arguments">The arguments, without the program's name.</param>
    /// <param name="schemes">The link schemes the app claims.</param>
    /// <param name="workingDirectory">The folder relative paths are from.</param>
    /// <param name="isSecondLaunch">Whether another launch handed these over.</param>
    /// <returns>The activation.</returns>
    public static Activation Parse(IReadOnlyList<string> arguments, IReadOnlyList<string> schemes, string workingDirectory, bool isSecondLaunch)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(schemes);
        ArgumentException.ThrowIfNullOrEmpty(workingDirectory);
        var files = new List<string>();
        var links = new List<string>();
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (ActivationArguments.IsLink(argument, schemes))
            {
                links.Add(argument);
            }
            else if (ActivationArguments.FileOf(argument, workingDirectory) is { } file)
            {
                files.Add(file);
            }
        }

        return new([.. arguments], files, links, isSecondLaunch);
    }
}
