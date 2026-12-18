// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The OLE <c>IDropSource</c> interface, which decides when a drag ends and how the pointer looks.</summary>
/// <remarks>Source: the <c>IDropSource</c> interface of oleidl.h. Each method returns an HRESULT.</remarks>
[GeneratedComInterface]
[Guid("00000121-0000-0000-C000-000000000046")]
[SupportedOSPlatform("windows")]
internal partial interface IWin32DropSource
{
    /// <summary>Says whether the drag goes on, drops or is cancelled.</summary>
    /// <param name="escapePressed">Nonzero when Escape was pressed.</param>
    /// <param name="keyState">The mouse buttons and keys held.</param>
    /// <returns>S_OK, DRAGDROP_S_DROP or DRAGDROP_S_CANCEL.</returns>
    [PreserveSig]
    int QueryContinueDrag(int escapePressed, uint keyState);

    /// <summary>Asks for the pointer's look for an effect.</summary>
    /// <param name="effect">The effect.</param>
    /// <returns>DRAGDROP_S_USEDEFAULTCURSORS.</returns>
    [PreserveSig]
    int GiveFeedback(uint effect);
}
