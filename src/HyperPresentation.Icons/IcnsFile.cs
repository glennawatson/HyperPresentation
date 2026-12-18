// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes a macOS <c>.icns</c> file: the sizes of an icon set, each at one and two times
/// (<see href="https://developer.apple.com/library/archive/documentation/GraphicsAnimation/Conceptual/HighResolutionOSX/Optimizing/Optimizing.html"/>),
/// as PNG images under the type codes Icon Services names. Apple publishes no specification of the file itself: it is the type
/// <c>icns</c> and the length of the file, then for each image its type code, its length and its data, with lengths big-endian.
/// </summary>
public static class IcnsFile
{
    /// <summary>The bytes of a type code and a length.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The bytes of a type code.</summary>
    private const int TypeBytes = 4;

    /// <summary>The images written, which never change.</summary>
    private static readonly IcnsImage[] StandardImages =
    [
        new("icp4", 16),
        new("icp5", 32),
        new("ic11", 32),
        new("ic12", 64),
        new("ic07", 128),
        new("ic13", 256),
        new("ic08", 256),
        new("ic14", 512),
        new("ic09", 512),
        new("ic10", 1024),
    ];

    /// <summary>Gets the images written.</summary>
    /// <returns>The images, smallest first, in an array the caller owns.</returns>
    public static IcnsImage[] Images() => [.. StandardImages];

    /// <summary>Writes the icon file of some art.</summary>
    /// <param name="art">The art.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Write(AppIconArt art, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);

        // Two images of one size, at one and two times, are the same pixels, drawn once.
        var drawn = new Dictionary<int, byte[]>();
        var length = HeaderBytes;
        foreach (var image in StandardImages)
        {
            ref var png = ref CollectionsMarshal.GetValueRefOrAddDefault(drawn, image.Size, out _);
            png ??= AppIconArt.Png(art, image.Size, cancellationToken);
            length += HeaderBytes + png.Length;
        }

        var file = new byte[length];
        "icns"u8.CopyTo(file);
        BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(TypeBytes), length);
        var at = HeaderBytes;
        foreach (var image in StandardImages)
        {
            var png = drawn[image.Size];
            for (var i = 0; i < TypeBytes; i++)
            {
                file[at + i] = (byte)image.Type[i];
            }

            BinaryPrimitives.WriteInt32BigEndian(file.AsSpan(at + TypeBytes), HeaderBytes + png.Length);
            png.CopyTo(file.AsSpan(at + HeaderBytes));
            at += HeaderBytes + png.Length;
        }

        return file;
    }
}
