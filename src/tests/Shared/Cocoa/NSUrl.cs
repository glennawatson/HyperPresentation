// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>A file <c>NSURL</c>.</summary>
internal sealed class NSUrl : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSUrl"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSUrl(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Makes the URL of a file.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The URL.</returns>
    internal static NSUrl CreateFileUrl(string path)
    {
        using NSString text = new(path);
        return new(ObjectiveCMessages.Send(NativeObjects.Class("NSURL"u8), NativeObjects.Selector("fileURLWithPath:"u8), text.Object));
    }

    /// <summary>Makes the URL of a link.</summary>
    /// <param name="text">The link, such as <c>sample:page/1</c>.</param>
    /// <returns>The URL.</returns>
    internal static NSUrl CreateLink(string text)
    {
        using NSString link = new(text);
        return new(ObjectiveCMessages.Send(NativeObjects.Class("NSURL"u8), NativeObjects.Selector("URLWithString:"u8), link.Object));
    }
}
