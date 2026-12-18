// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>The <c>IFileDialog</c> interface, which the open and save dialogs share.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the Shell dialogs use, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("42F85136-DB7E-439C-85F1-E4075D135FC8")]
[SupportedOSPlatform("windows")]
internal partial interface IFileDialog : IModalWindow
{
    /// <summary>Sets the kinds of file the dialog offers.</summary>
    /// <param name="count">The number of kinds.</param>
    /// <param name="types">The addresses of each kind's name and then its patterns, as the COMDLG_FILTERSPEC array lays them out. The strings must outlive the dialog.</param>
    void SetFileTypes(uint count, ReadOnlySpan<nint> types);

    /// <summary>Picks the kind shown first. It is never called, and holds the slot.</summary>
    /// <param name="index">The kind's number, from one.</param>
    void SetFileTypeIndex(uint index);

    /// <summary>Gets the kind picked. It is never called, and holds the slot.</summary>
    /// <param name="index">Receives the kind's number.</param>
    void GetFileTypeIndex(out uint index);

    /// <summary>Listens to the dialog. It is never called, and holds the slot.</summary>
    /// <param name="events">The listener.</param>
    /// <param name="cookie">Receives the registration.</param>
    void Advise(nint events, out uint cookie);

    /// <summary>Stops listening. It is never called, and holds the slot.</summary>
    /// <param name="cookie">The registration.</param>
    void Unadvise(uint cookie);

    /// <summary>Sets the options.</summary>
    /// <param name="options">The FOS_ flags.</param>
    void SetOptions(uint options);

    /// <summary>Gets the options.</summary>
    /// <param name="options">Receives the FOS_ flags.</param>
    void GetOptions(out uint options);

    /// <summary>Sets the folder used when none was used before. It is never called, and holds the slot.</summary>
    /// <param name="folder">The folder.</param>
    void SetDefaultFolder(IShellItem folder);

    /// <summary>Sets the folder the dialog opens in.</summary>
    /// <param name="folder">The folder.</param>
    void SetFolder(IShellItem folder);

    /// <summary>Gets the folder shown. It is never called, and holds the slot.</summary>
    /// <returns>The folder.</returns>
    IShellItem GetFolder();

    /// <summary>Gets the item selected. It is never called, and holds the slot.</summary>
    /// <returns>The item.</returns>
    IShellItem GetCurrentSelection();

    /// <summary>Sets the file name shown.</summary>
    /// <param name="name">The name.</param>
    void SetFileName(string name);

    /// <summary>Gets the file name typed. It is never called, and holds the slot.</summary>
    /// <param name="name">Receives UTF-16 text that the caller frees with CoTaskMemFree.</param>
    void GetFileName(out nint name);

    /// <summary>Sets the title.</summary>
    /// <param name="title">The title.</param>
    void SetTitle(string title);

    /// <summary>Sets the text of the accept button. It is never called, and holds the slot.</summary>
    /// <param name="text">The text.</param>
    void SetOkButtonLabel(string text);

    /// <summary>Sets the label of the file name box. It is never called, and holds the slot.</summary>
    /// <param name="text">The text.</param>
    void SetFileNameLabel(string text);

    /// <summary>Gets the item chosen.</summary>
    /// <returns>The item, which the caller releases.</returns>
    IShellItem GetResult();

    /// <summary>Adds a place to the sidebar. It is never called, and holds the slot.</summary>
    /// <param name="place">The place.</param>
    /// <param name="position">Where it goes.</param>
    void AddPlace(IShellItem place, uint position);

    /// <summary>Sets the extension added to names. It is never called, and holds the slot.</summary>
    /// <param name="extension">The extension.</param>
    void SetDefaultExtension(string extension);

    /// <summary>Closes the dialog. It is never called, and holds the slot.</summary>
    /// <param name="result">The result the dialog gives.</param>
    void Close(int result);

    /// <summary>Names the dialog's saved state. It is never called, and holds the slot.</summary>
    /// <param name="clientId">The identity.</param>
    void SetClientGuid(in Guid clientId);

    /// <summary>Clears the dialog's saved state. It is never called, and holds the slot.</summary>
    void ClearClientData();

    /// <summary>Sets a filter. It is never called, and holds the slot.</summary>
    /// <param name="filter">The filter.</param>
    void SetFilter(nint filter);
}
