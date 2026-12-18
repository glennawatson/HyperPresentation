// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The OLE <c>IDataObject</c> interface, which hands the data of a drag to the application dropped on.</summary>
/// <remarks>Source: the <c>IDataObject</c> interface of objidl.h. Each method returns an HRESULT, and pointers are passed as addresses.</remarks>
[GeneratedComInterface]
[Guid("0000010e-0000-0000-C000-000000000046")]
[SupportedOSPlatform("windows")]
internal partial interface IWin32DataObject
{
    /// <summary>Gives the data of one format.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <param name="medium">A STGMEDIUM to fill.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetData(nint format, nint medium);

    /// <summary>Writes into a medium the caller made.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <param name="medium">A STGMEDIUM.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetDataHere(nint format, nint medium);

    /// <summary>Tells whether a format would be given.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int QueryGetData(nint format);

    /// <summary>Gives the standard form of a format.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <param name="result">A FORMATETC to fill.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetCanonicalFormatEtc(nint format, nint result);

    /// <summary>Takes data.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <param name="medium">A STGMEDIUM.</param>
    /// <param name="release">Whether the object frees the medium.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int SetData(nint format, nint medium, int release);

    /// <summary>Lists the formats.</summary>
    /// <param name="direction">1 to get data, 2 to set it.</param>
    /// <param name="enumerator">Receives an IEnumFORMATETC.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int EnumFormatEtc(uint direction, out nint enumerator);

    /// <summary>Asks to be told of changes.</summary>
    /// <param name="format">A FORMATETC.</param>
    /// <param name="flags">The advise flags.</param>
    /// <param name="sink">The sink.</param>
    /// <param name="connection">Receives the connection.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int DAdvise(nint format, uint flags, nint sink, out uint connection);

    /// <summary>Ends a connection.</summary>
    /// <param name="connection">The connection.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int DUnadvise(uint connection);

    /// <summary>Lists the connections.</summary>
    /// <param name="enumerator">Receives the list.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int EnumDAdvise(out nint enumerator);
}
