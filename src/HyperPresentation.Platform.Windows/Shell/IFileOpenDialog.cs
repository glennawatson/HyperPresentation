// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>The <c>IFileOpenDialog</c> interface, which adds the choice of several files.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the Shell dialogs use, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("D57C7288-D4AD-4768-BE02-9D969532D960")]
[SupportedOSPlatform("windows")]
internal partial interface IFileOpenDialog : IFileDialog
{
    /// <summary>Gets every item chosen.</summary>
    /// <returns>The items, which the caller releases.</returns>
    IShellItemArray GetResults();

    /// <summary>Gets the items selected. It is never called, and holds the slot.</summary>
    /// <returns>The items.</returns>
    IShellItemArray GetSelectedItems();
}
