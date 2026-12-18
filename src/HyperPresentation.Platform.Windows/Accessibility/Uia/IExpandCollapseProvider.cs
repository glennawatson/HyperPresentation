// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>The <c>IExpandCollapseProvider</c> interface, which opens and closes an element.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the UI Automation provider uses, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface]
[Guid("d847d3a5-cab0-4a98-8c32-ecb45c59ad24")]
[SupportedOSPlatform("windows")]
internal partial interface IExpandCollapseProvider
{
    /// <summary>Opens the element.</summary>
    void Expand();

    /// <summary>Closes the element.</summary>
    void Collapse();

    /// <summary>Gets whether the element is open.</summary>
    /// <param name="state">Receives the state.</param>
    void GetExpandCollapseState(out ExpandCollapseState state);
}
