// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Platform;

/// <summary>The folders an app's saved state goes in, which each platform project works out for its system.</summary>
/// <param name="Settings">The folder for what a person chose, which follows them between computers where the system supports it.</param>
/// <param name="State">The folder for what belongs to this computer, such as window places and recent files.</param>
[DebuggerDisplay("AppFolders: {Settings}")]
public sealed record AppFolders(string Settings, string State)
{
    /// <summary>Refuses an app id that cannot name a folder of its own.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <exception cref="ArgumentException">The id is blank, names a parent folder or holds a path separator.</exception>
    public static void ThrowIfNotFolderName(string applicationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        if (applicationId.AsSpan().ContainsAny('/', '\\') || applicationId is "." or "..")
        {
            throw new ArgumentException($"\"{applicationId}\" cannot name a folder.", nameof(applicationId));
        }
    }

    /// <summary>Finds a base folder: the one an environment variable names when it is a full path, or else one under the home folder.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="variable">The variable's name.</param>
    /// <param name="home">The home folder.</param>
    /// <param name="fallback">The folder names under the home folder.</param>
    /// <returns>The folder.</returns>
    public static string BaseFolder(Func<string, string?> environment, string variable, string home, params ReadOnlySpan<string> fallback)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (environment(variable) is { Length: > 0 } set && Path.IsPathFullyQualified(set))
        {
            return set;
        }

        var folder = home;
        foreach (var part in fallback)
        {
            folder = Path.Combine(folder, part);
        }

        return folder;
    }
}
