// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>The <c>IRawElementProviderFragmentRoot</c> interface, which a window's root element adds to look up elements.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the UI Automation provider uses, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface]
[Guid("620ce2a5-ab8f-40a9-86cb-de3c75599b58")]
[SupportedOSPlatform("windows")]
internal partial interface IRawElementProviderFragmentRoot
{
    /// <summary>Finds the element at a point.</summary>
    /// <param name="x">Pixels from the left of the screen.</param>
    /// <param name="y">Pixels from the top of the screen.</param>
    /// <returns>The element, or <see langword="null"/> when there is none.</returns>
    IRawElementProviderFragment? ElementProviderFromPoint(double x, double y);

    /// <summary>Finds the element with the keyboard focus.</summary>
    /// <returns>The element, or <see langword="null"/> when none in the window has it.</returns>
    IRawElementProviderFragment? GetFocus();
}
