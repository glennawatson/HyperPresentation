// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Copies files and pictures to and from the general pasteboard.</summary>
/// <remarks>
/// Source: <c>NSPasteboard</c> of AppKit and the <c>public.file-url</c>, <c>public.png</c> and <c>public.tiff</c> uniform type identifiers.
/// Every method runs on the main thread inside an autorelease pool of its own.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
public static class CocoaPasteboard
{
    /// <summary>The type of a file's URL.</summary>
    private const string FileUrlType = "public.file-url";

    /// <summary>The type of a PNG picture.</summary>
    private const string PngType = "public.png";

    /// <summary>The type of a TIFF picture, which AppKit programs put beside or instead of PNG.</summary>
    private const string TiffType = "public.tiff";

    /// <summary>Replaces what is on the pasteboard with files.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <param name="paths">The paths.</param>
    /// <returns><see langword="true"/> when the pasteboard took them.</returns>
    public static bool SetFiles(IObjectiveCHolds holds, string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (paths.Length == 0)
        {
            return false;
        }

        using var pool = AutoreleasePoolScope.Push();
        var pasteboard = General();
        _ = ObjectiveCMessages.SendInteger(pasteboard, CocoaSelectors.ClearContents);
        return ObjectiveCMessages.SendBoolean(pasteboard, CocoaSelectors.WriteObjects, CocoaArrays.Of(FileUrls(holds, paths)));
    }

    /// <summary>Makes a file URL object for each path.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <param name="paths">The paths.</param>
    /// <returns>The autoreleased URLs.</returns>
    public static nint[] FileUrls(IObjectiveCHolds holds, string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var urls = new nint[paths.Length];
        var type = CocoaFrameworks.Class("NSURL"u8).AsObject;
        for (var i = 0; i < paths.Length; i++)
        {
            urls[i] = FoundationStrings.Send(holds, type, CocoaSelectors.FileUrlWithoutKind, paths[i]).ToPointer();
        }

        return urls;
    }

    /// <summary>Reads the files on the pasteboard.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <returns>The paths, or <see langword="null"/> when there are none.</returns>
    public static string[]? GetFiles(IObjectiveCHolds holds)
    {
        using var pool = AutoreleasePoolScope.Push();
        var items = ObjectiveCMessages.Send(General(), CocoaSelectors.PasteboardItems);
        var count = items.IsNone ? 0 : ObjectiveCMessages.SendInteger(items, CocoaSelectors.Count);
        var paths = new List<string>();
        for (nint i = 0; i < count; i++)
        {
            var item = ObjectiveCMessages.Send(items, CocoaSelectors.ObjectAtIndex, (nuint)i);
            var text = FoundationStrings.Send(holds, item, CocoaSelectors.StringForType, FileUrlType);
            if (text.IsNone)
            {
                continue;
            }

            var url = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSURL"u8).AsObject, CocoaSelectors.UrlWithString, text);
            var path = url.IsNone ? ObjectiveCObject.None : ObjectiveCMessages.Send(url, CocoaSelectors.Path);
            if (!path.IsNone)
            {
                paths.Add(FoundationStrings.Read(path));
            }
        }

        return paths.Count == 0 ? null : [.. paths];
    }

    /// <summary>Replaces what is on the pasteboard with a PNG picture.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <param name="png">The PNG bytes.</param>
    /// <returns><see langword="true"/> when the pasteboard took it.</returns>
    public static bool SetPng(IObjectiveCHolds holds, ReadOnlySpan<byte> png)
    {
        using var pool = AutoreleasePoolScope.Push();
        var data = new ObjectiveCObject(NativeMethods.SendData(
            CocoaFrameworks.Class("NSData"u8).ToPointer(),
            CocoaSelectors.DataWithBytes.ToPointer(),
            png,
            (nuint)png.Length));
        var pasteboard = General();
        _ = ObjectiveCMessages.SendInteger(pasteboard, CocoaSelectors.ClearContents);
        using var type = FoundationStrings.Create(holds, PngType);
        return NativeMethods.SendBooleanResult(
            pasteboard.ToPointer(),
            CocoaSelectors.SetDataForType.ToPointer(),
            data.ToPointer(),
            ObjectiveCReference.ObjectOf(type).ToPointer()) != 0;
    }

    /// <summary>Reads the picture on the pasteboard, still encoded.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <returns>The PNG or TIFF bytes, or <see langword="null"/> when there is no picture.</returns>
    public static byte[]? GetPicture(IObjectiveCHolds holds)
    {
        using var pool = AutoreleasePoolScope.Push();
        return DataOf(holds, PngType) ?? DataOf(holds, TiffType);
    }

    /// <summary>Gets the general pasteboard, which AppKit keeps.</summary>
    /// <returns>The pasteboard.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject General() =>
        ObjectiveCMessages.Send(CocoaFrameworks.Class("NSPasteboard"u8).AsObject, CocoaSelectors.GeneralPasteboard);

    /// <summary>Copies the data of one type off the pasteboard.</summary>
    /// <param name="holds">Gives back the strings made.</param>
    /// <param name="type">The type.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    private static byte[]? DataOf(IObjectiveCHolds holds, string type)
    {
        var data = FoundationStrings.Send(holds, General(), CocoaSelectors.DataForType, type);
        var length = data.IsNone ? 0 : ObjectiveCMessages.SendInteger(data, CocoaSelectors.Length);
        if (length is <= 0 or > int.MaxValue)
        {
            return null;
        }

        var bytes = new byte[(int)length];
        Marshal.Copy(ObjectiveCMessages.Send(data, CocoaSelectors.Bytes).ToPointer(), bytes, 0, bytes.Length);
        return bytes;
    }
}
