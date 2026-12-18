// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Shows the app's icon in the Dock. An app bundle names its icon file in <c>CFBundleIconFile</c>, which the Dock reads itself; a
/// program run outside a bundle sets the image
/// (<see href="https://developer.apple.com/documentation/appkit/nsapplication/applicationiconimage"/>).
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaDockIcon
{
    /// <summary>Sets the application's icon from an icon file's bytes.</summary>
    /// <param name="application">The <c>NSApplication</c>.</param>
    /// <param name="icon">The file's bytes; empty leaves the Dock as it is.</param>
    [ExcludeFromCodeCoverage] // Needs AppKit, which only a Mac has.
    public static void Show(ObjectiveCObject application, ReadOnlySpan<byte> icon)
    {
        if (icon.IsEmpty)
        {
            return;
        }

        var data = NativeMethods.SendData(
            CocoaFrameworks.Class("NSData"u8).ToPointer(),
            CocoaSelectors.DataWithBytes.ToPointer(),
            icon,
            (nuint)icon.Length);
        var allocated = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSImage"u8).AsObject, CocoaSelectors.Alloc);
        var image = ObjectiveCMessages.Send(allocated, CocoaSelectors.InitWithData, new ObjectiveCObject(data));

        // The application retains the image it is given.
        ObjectiveCMessages.SendVoid(application, CocoaSelectors.SetApplicationIconImage, image.ToPointer());
        ObjectiveCMessages.SendVoid(image, CocoaSelectors.Release);
    }
}
