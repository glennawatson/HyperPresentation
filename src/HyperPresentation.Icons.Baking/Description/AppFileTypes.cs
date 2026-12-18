// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Description;

/// <summary>What each system's files say of the kinds of file an app opens.</summary>
public static class AppFileTypes
{
    /// <summary>
    /// Gets whether a media type is the app's own to define, one of the unregistered (<c>x-</c>) or vendor (<c>vnd.</c>) trees of
    /// RFC 6838 (<see href="https://www.rfc-editor.org/rfc/rfc6838#section-3"/>). A standard type is already known to every system, and
    /// an app only says it opens it.
    /// </summary>
    /// <param name="mediaType">The media type.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsOwn(string mediaType)
    {
        ArgumentNullException.ThrowIfNull(mediaType);
        var subtype = mediaType.AsSpan(mediaType.IndexOf('/', StringComparison.Ordinal) + 1);
        return subtype.StartsWith("x-", StringComparison.Ordinal) || subtype.StartsWith("vnd.", StringComparison.Ordinal);
    }
}
