// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Platform;

namespace HyperPresentation.Platform.MacOS;

/// <summary>Where an app's state goes on macOS: its folder under Application Support.</summary>
public static class MacOSFolders
{
    /// <summary>Finds an app's folders, which on macOS are one folder.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="home">The home folder.</param>
    /// <returns>The folders.</returns>
    /// <exception cref="ArgumentException">The id cannot name a folder.</exception>
    public static AppFolders For(string applicationId, string home)
    {
        AppFolders.ThrowIfNotFolderName(applicationId);
        ArgumentNullException.ThrowIfNull(home);
        var support = Path.Combine(home, "Library", "Application Support", applicationId);
        return new(support, support);
    }
}
