// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>The <c>IModalWindow</c> interface, which shows a dialog and waits.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the Shell dialogs use, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16, Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("B4DB1657-70D7-485E-8E3E-6FCB5A5C1802")]
[SupportedOSPlatform("windows")]
internal partial interface IModalWindow
{
    /// <summary>Shows the window until it closes.</summary>
    /// <param name="owner">The owner window.</param>
    /// <returns>An HRESULT; the user cancelling gives <c>ERROR_CANCELLED</c>, which is a result and not a failure.</returns>
    [PreserveSig]
    int Show(nint owner);
}
