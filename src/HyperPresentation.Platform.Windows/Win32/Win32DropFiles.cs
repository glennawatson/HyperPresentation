// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;
using System.Text;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Builds and reads the <c>CF_HDROP</c> data that carries file paths on the clipboard and in a drag.</summary>
/// <remarks>Source: the <c>DROPFILES</c> structure of shlobj_core.h: a 20 byte header, then the paths as UTF-16, each ending with a null, and one more null.</remarks>
[SupportedOSPlatform("windows")]
public static class Win32DropFiles
{
    /// <summary>The clipboard format number of CF_HDROP.</summary>
    public static readonly uint Format = 15;

    /// <summary>The size of the DROPFILES header.</summary>
    private const int HeaderSize = 20;

    /// <summary>The offset of the fWide member, which says the paths are UTF-16.</summary>
    private const int WideOffset = 16;

    /// <summary>Builds the data for some paths.</summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Build(string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var length = HeaderSize + sizeof(char);
        foreach (var path in paths)
        {
            length += (path.Length + 1) * sizeof(char);
        }

        var data = new byte[length];
        BinaryPrimitives.WriteInt32LittleEndian(data, HeaderSize);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(WideOffset), 1);
        var offset = HeaderSize;
        foreach (var path in paths)
        {
            offset += Encoding.Unicode.GetBytes(path, data.AsSpan(offset)) + sizeof(char);
        }

        return data;
    }

    /// <summary>Reads the paths out of the data, which another program wrote and may be damaged.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The paths, empty when the bytes are no list of UTF-16 paths.</returns>
    public static string[] Read(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize || BinaryPrimitives.ReadInt32LittleEndian(data[WideOffset..]) == 0)
        {
            return [];
        }

        var start = BinaryPrimitives.ReadInt32LittleEndian(data);
        if (start < HeaderSize || start >= data.Length)
        {
            return [];
        }

        var text = Encoding.Unicode.GetString(data[start..]);
        var paths = new List<string>();
        foreach (var path in text.Split('\0'))
        {
            if (path.Length == 0)
            {
                break;
            }

            paths.Add(path);
        }

        return [.. paths];
    }
}
