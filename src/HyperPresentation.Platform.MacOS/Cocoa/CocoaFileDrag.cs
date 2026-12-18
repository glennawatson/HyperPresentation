// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Drags files out of a view, as its <c>NSDraggingSource</c>.</summary>
/// <remarks>
/// Source: <c>NSView beginDraggingSessionWithItems:event:source:</c>, <c>NSDraggingItem</c> and the <c>NSDraggingSource</c> protocol of
/// AppKit. A drag starts from the mouse event being handled.
/// </remarks>
[DebuggerDisplay("CocoaFileDrag")]
[SupportedOSPlatform("macos26.0")]
public sealed class CocoaFileDrag : IDisposable
{
    /// <summary>The side of the icon drawn under the pointer, in points.</summary>
    private const double IconSide = 32;

    /// <summary>The source object, which this owns.</summary>
    private readonly ObjectiveCReference _source;

    /// <summary>Gives back the strings made for a drag.</summary>
    private readonly IObjectiveCHolds _holds;

    /// <summary>Initializes a new instance of the <see cref="CocoaFileDrag"/> class.</summary>
    /// <param name="holds">Gives the objects back when disposed.</param>
    /// <exception cref="InvalidOperationException">The runtime refused the class or made no object.</exception>
    public CocoaFileDrag(IObjectiveCHolds holds)
    {
        _holds = holds;
        var type = ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), ClassName, CocoaDragCallbacks.Methods());
        _ = NativeMethods.AddProtocol(type.Class.ToPointer(), NativeMethods.GetProtocol("NSDraggingSource\0"u8));
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(type.Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _source = ObjectiveCReference.Adopt(holds, made.ToPointer()) ?? throw new InvalidOperationException("The drag source class made no object.");
    }

    /// <summary>Gets the name of the source class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationDragSource"u8;

    /// <summary>Starts dragging files.</summary>
    /// <param name="view">The view the drag starts in.</param>
    /// <param name="mouseEvent">The mouse press or drag being handled.</param>
    /// <param name="paths">The paths.</param>
    /// <returns><see langword="true"/> when AppKit started a session.</returns>
    public bool Start(ObjectiveCObject view, ObjectiveCObject mouseEvent, string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (mouseEvent.IsNone || paths.Length == 0)
        {
            return false;
        }

        using var pool = AutoreleasePoolScope.Push();
        var at = CocoaMessages.SendPoint(mouseEvent, CocoaSelectors.LocationInWindow);
        var frame = new CoreGraphicsRect(at.X, at.Y, IconSide, IconSide);
        var workspace = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSWorkspace"u8).AsObject, CocoaSelectors.SharedWorkspace);
        var urls = CocoaPasteboard.FileUrls(_holds, paths);
        var items = new nint[urls.Length];
        for (var i = 0; i < urls.Length; i++)
        {
            var item = ObjectiveCMessages.Send(
                ObjectiveCMessages.Send(CocoaFrameworks.Class("NSDraggingItem"u8).AsObject, CocoaSelectors.Alloc),
                CocoaSelectors.InitWithPasteboardWriter,
                new ObjectiveCObject(urls[i]));
            var icon = FoundationStrings.Send(_holds, workspace, CocoaSelectors.IconForFile, paths[i]);
            NativeMethods.SendVoidRectObject(item.ToPointer(), CocoaSelectors.SetDraggingFrame.ToPointer(), frame, icon.ToPointer());

            // The array keeps the item; the pool gives back the hold alloc gave.
            items[i] = ObjectiveCMessages.Send(item, CocoaSelectors.Autorelease).ToPointer();
        }

        return NativeMethods.SendThreeObjects(
            view.ToPointer(),
            CocoaSelectors.BeginDraggingSession.ToPointer(),
            CocoaArrays.Of(items).ToPointer(),
            mouseEvent.ToPointer(),
            _source.Object.ToPointer()) != 0;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _source.Dispose();
}
