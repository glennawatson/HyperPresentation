// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The data of a drag of files out of a window, given in the <c>CF_HDROP</c> format.</summary>
/// <param name="files">The CF_HDROP data.</param>
/// <param name="memory">The calls that make and lock the memory the data is handed over in.</param>
/// <remarks>Internal: it is the COM object handed to <c>DoDragDrop</c>, which only <see cref="Win32FileDrag"/> makes.</remarks>
[GeneratedComClass]
[SupportedOSPlatform("windows")]
[DebuggerDisplay("Win32DragDataObject: {_files.Length} bytes")]
internal sealed partial class Win32DragDataObject(byte[] files, Win32ClipboardMemory memory) : IWin32DataObject
{
    /// <summary>The offset of the device pointer in a FORMATETC.</summary>
    private const int DeviceOffset = 8;

    /// <summary>The offset of the aspect in a FORMATETC.</summary>
    private const int AspectOffset = 16;

    /// <summary>The offset of the index in a FORMATETC.</summary>
    private const int IndexOffset = 20;

    /// <summary>The offset of the medium kind in a FORMATETC.</summary>
    private const int TymedOffset = 24;

    /// <summary>The size of a FORMATETC on a 64 bit system.</summary>
    private const int FormatSize = 32;

    /// <summary>The offset of the handle in a STGMEDIUM.</summary>
    private const int HandleOffset = 8;

    /// <summary>The offset of the releasing object in a STGMEDIUM.</summary>
    private const int ReleaseOffset = 16;

    /// <summary>The medium kind of global memory.</summary>
    private const int TymedGlobal = 1;

    /// <summary>The aspect of the content itself.</summary>
    private const int ContentAspect = 1;

    /// <summary>The direction that lists the formats for reading.</summary>
    private const uint GetDirection = 1;

    /// <summary>The result of a success.</summary>
    private const int Ok = 0;

    /// <summary>The result that says the formats are the same.</summary>
    private const int SameFormat = 0x00040130;

    /// <summary>The result of a format this object does not give.</summary>
    private const int BadFormat = unchecked((int)0x80040064);

    /// <summary>The result of a method this object does not have.</summary>
    private const int NotImplemented = unchecked((int)0x80004001);

    /// <summary>The result of advising, which this object does not offer.</summary>
    private const int NoAdvise = unchecked((int)0x80040003);

    /// <summary>The result of running out of memory.</summary>
    private const int OutOfMemory = unchecked((int)0x8007000E);

    /// <summary>The CF_HDROP data.</summary>
    private readonly byte[] _files = files;

    /// <summary>Initializes a new instance of the <see cref="Win32DragDataObject"/> class over the system's memory.</summary>
    /// <param name="files">The CF_HDROP data.</param>
    internal Win32DragDataObject(byte[] files)
        : this(files, Win32ClipboardMemory.Native())
    {
    }

    /// <inheritdoc/>
    public int GetData(nint format, nint medium)
    {
        if (QueryGetData(format) != Ok || medium == 0)
        {
            return BadFormat;
        }

        var handle = Win32GlobalMemory.Copy(_files, memory);
        if (handle == 0)
        {
            return OutOfMemory;
        }

        Marshal.WriteInt32(medium, TymedGlobal);
        Marshal.WriteIntPtr(medium, HandleOffset, handle);
        Marshal.WriteIntPtr(medium, ReleaseOffset, 0);
        return Ok;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetDataHere(nint format, nint medium) => NotImplemented;

    /// <inheritdoc/>
    public int QueryGetData(nint format)
    {
        if (format == 0 || (ushort)Marshal.ReadInt16(format) != Win32DropFiles.Format)
        {
            return BadFormat;
        }

        return (Marshal.ReadInt32(format, TymedOffset) & TymedGlobal) != 0 && Marshal.ReadInt32(format, AspectOffset) == ContentAspect ? Ok : BadFormat;
    }

    /// <inheritdoc/>
    public int GetCanonicalFormatEtc(nint format, nint result)
    {
        if (format == 0 || result == 0)
        {
            return SameFormat;
        }

        // The caller reads the output even when told the formats are the same, and it must name no device.
        for (var offset = 0; offset < FormatSize; offset += sizeof(long))
        {
            Marshal.WriteInt64(result, offset, offset == DeviceOffset ? 0 : Marshal.ReadInt64(format, offset));
        }

        return SameFormat;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SetData(nint format, nint medium, int release) => NotImplemented;

    /// <inheritdoc/>
    public int EnumFormatEtc(uint direction, out nint enumerator)
    {
        enumerator = 0;
        if (direction != GetDirection)
        {
            return NotImplemented;
        }

        Span<byte> formats = stackalloc byte[FormatSize];
        formats.Clear();
        _ = BitConverter.TryWriteBytes(formats, (ushort)Win32DropFiles.Format);
        _ = BitConverter.TryWriteBytes(formats[AspectOffset..], ContentAspect);
        _ = BitConverter.TryWriteBytes(formats[IndexOffset..], -1);
        _ = BitConverter.TryWriteBytes(formats[TymedOffset..], TymedGlobal);
        _ = BitConverter.TryWriteBytes(formats[DeviceOffset..], 0L);
        return NativeMethods.SHCreateStdEnumFmtEtc(1, formats, out enumerator);
    }

    /// <inheritdoc/>
    public int DAdvise(nint format, uint flags, nint sink, out uint connection)
    {
        connection = 0;
        return NoAdvise;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int DUnadvise(uint connection) => NoAdvise;

    /// <inheritdoc/>
    public int EnumDAdvise(out nint enumerator)
    {
        enumerator = 0;
        return NoAdvise;
    }
}
