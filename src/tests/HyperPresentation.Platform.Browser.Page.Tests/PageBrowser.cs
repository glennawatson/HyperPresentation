// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>A browser the page is opened in.</summary>
public enum PageBrowser
{
    /// <summary>Chromium, or a browser built on it such as Chrome, with no window.</summary>
    Chromium = 0,

    /// <summary>The Firefox browser, with no window.</summary>
    Firefox = 1,

    /// <summary>Chromium with a window people can see, on a machine that has a display.</summary>
    ChromiumWindow = 2,
}
