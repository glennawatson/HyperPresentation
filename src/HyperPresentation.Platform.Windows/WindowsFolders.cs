// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Platform;

namespace HyperPresentation.Platform.Windows;

/// <summary>Where an app's state goes on Windows: the roaming and local application data folders.</summary>
public static class WindowsFolders
{
    /// <summary>Finds an app's folders.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="home">The home folder.</param>
    /// <returns>The folders.</returns>
    /// <exception cref="ArgumentException">The id cannot name a folder.</exception>
    public static AppFolders For(string applicationId, Func<string, string?> environment, string home)
    {
        AppFolders.ThrowIfNotFolderName(applicationId);
        ArgumentNullException.ThrowIfNull(home);
        return new(
            Path.Combine(AppFolders.BaseFolder(environment, "APPDATA", home, "AppData", "Roaming"), applicationId),
            Path.Combine(AppFolders.BaseFolder(environment, "LOCALAPPDATA", home, "AppData", "Local"), applicationId));
    }
}
