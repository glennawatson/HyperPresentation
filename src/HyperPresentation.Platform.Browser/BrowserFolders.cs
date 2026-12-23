// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Platform;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Where an app's state goes in a browser: folders of the page's own file system, which is kept in memory and gone when the page is
/// closed unless the app mounts storage that lasts.
/// </summary>
public static class BrowserFolders
{
    /// <summary>Finds an app's folders.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="home">The home folder of the page's file system.</param>
    /// <returns>The folders.</returns>
    /// <exception cref="ArgumentException">The id cannot name a folder.</exception>
    public static AppFolders For(string applicationId, string home)
    {
        AppFolders.ThrowIfNotFolderName(applicationId);
        ArgumentNullException.ThrowIfNull(home);
        return new(Path.Combine(home, ".config", applicationId), Path.Combine(home, ".local", "state", applicationId));
    }
}
