// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>The page a browser is sent to, and what serves it.</summary>
/// <param name="Listener">The listener that answers the page's requests.</param>
/// <param name="Address">The page's address.</param>
/// <param name="Root">The folder the page's files are served from.</param>
/// <param name="ChosenFiles">A folder for the files the page asks to be chosen.</param>
internal sealed record ServedPage(HttpListener Listener, string Address, string Root, string ChosenFiles);
