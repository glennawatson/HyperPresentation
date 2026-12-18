// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Description;

/// <summary>
/// The uniform type identifiers macOS gives the standard media types
/// (<see href="https://developer.apple.com/documentation/uniformtypeidentifiers/uttype/system-declared-uniform-type-identifiers"/>),
/// which <c>LSItemContentTypes</c> names the documents an app opens by.
/// </summary>
public static class MacContentTypes
{
    /// <summary>The identifier of each standard media type macOS declares.</summary>
    private static readonly Dictionary<string, string> Identifiers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = "com.adobe.pdf",
        ["application/json"] = "public.json",
        ["application/xml"] = "public.xml",
        ["application/zip"] = "public.zip-archive",
        ["application/rtf"] = "public.rtf",
        ["application/epub+zip"] = "org.idpf.epub-container",
        ["image/png"] = "public.png",
        ["image/jpeg"] = "public.jpeg",
        ["image/gif"] = "com.compuserve.gif",
        ["image/tiff"] = "public.tiff",
        ["image/bmp"] = "com.microsoft.bmp",
        ["image/webp"] = "org.webmproject.webp",
        ["image/heic"] = "public.heic",
        ["image/svg+xml"] = "public.svg-image",
        ["text/plain"] = "public.plain-text",
        ["text/html"] = "public.html",
        ["text/csv"] = "public.comma-separated-values-text",
        ["text/markdown"] = "net.daringfireball.markdown",
        ["audio/mpeg"] = "public.mp3",
        ["audio/mp4"] = "public.mpeg-4-audio",
        ["audio/wav"] = "com.microsoft.waveform-audio",
        ["video/mp4"] = "public.mpeg-4",
        ["video/quicktime"] = "com.apple.quicktime-movie",
    };

    /// <summary>Gets the identifier macOS declares for a standard media type.</summary>
    /// <param name="mediaType">The media type.</param>
    /// <returns>The identifier, or <see langword="null"/> when macOS declares none for it.</returns>
    public static string? Identifier(string mediaType)
    {
        ArgumentNullException.ThrowIfNull(mediaType);
        return Identifiers.GetValueOrDefault(mediaType);
    }
}
