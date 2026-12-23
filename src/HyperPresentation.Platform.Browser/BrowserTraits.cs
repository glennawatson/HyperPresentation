// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser;

/// <summary>What browser windows tell the controls about themselves, which follows the system the browser runs on.</summary>
public static class BrowserTraits
{
    /// <summary>Finds the traits of a page.</summary>
    /// <param name="apple">Whether the page runs on an Apple system.</param>
    /// <returns>The Mac's conventions on an Apple system and Windows' elsewhere, which is what most browsers there follow.</returns>
    public static PlatformTraits For(bool apple) => new(apple ? InputConventions.MacOS : InputConventions.Windows, RenderBackendKind.WebGl);
}
