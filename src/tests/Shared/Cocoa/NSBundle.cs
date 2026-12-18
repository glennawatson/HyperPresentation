// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSBundle</c>.</summary>
internal sealed class NSBundle : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSBundle"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSBundle(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets the program the system would start.</summary>
    internal string? ExecutablePath => NativeObjects.Text(Object, "executablePath"u8);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Loads a bundle.</summary>
    /// <param name="path">The bundle's folder.</param>
    /// <returns>The bundle.</returns>
    internal static NSBundle FromPath(string path)
    {
        using NSString text = new(path);
        return new(ObjectiveCMessages.Send(NativeObjects.Class("NSBundle"u8), NativeObjects.Selector("bundleWithPath:"u8), text.Object));
    }

    /// <summary>Reads a text value of the bundle's property list.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/> when the list has none.</returns>
    internal string? ObjectForInfoDictionary(string key)
    {
        using NSString text = new(key);
        var value = ObjectiveCMessages.Send(Object, NativeObjects.Selector("objectForInfoDictionaryKey:"u8), text.Object);
        return value.IsNone ? null : FoundationStrings.Read(value);
    }
}
