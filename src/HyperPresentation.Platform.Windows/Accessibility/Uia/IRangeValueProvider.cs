// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>The UI Automation range value pattern, which sliders, spin boxes, progress bars and scroll bars offer.</summary>
[GeneratedComInterface]
[Guid("36dc7aef-33e6-4691-afe1-2be7274b3d33")]
[SupportedOSPlatform("windows")]
internal partial interface IRangeValueProvider
{
    /// <summary>Sets the number.</summary>
    /// <param name="value">The number.</param>
    void SetValue(double value);

    /// <summary>Gets the number.</summary>
    /// <returns>The number.</returns>
    double GetValue();

    /// <summary>Gets whether the number cannot be set.</summary>
    /// <returns><see langword="true"/> when it cannot.</returns>
    [return: MarshalAs(UnmanagedType.Bool)]
    bool GetIsReadOnly();

    /// <summary>Gets the highest number.</summary>
    /// <returns>The number.</returns>
    double GetMaximum();

    /// <summary>Gets the lowest number.</summary>
    /// <returns>The number.</returns>
    double GetMinimum();

    /// <summary>Gets the change of a large step.</summary>
    /// <returns>The change.</returns>
    double GetLargeChange();

    /// <summary>Gets the change of one step.</summary>
    /// <returns>The change.</returns>
    double GetSmallChange();
}
