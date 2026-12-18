// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>The <c>IShellItem</c> interface, which names a file or folder.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the Shell dialogs use, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface]
[Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
[SupportedOSPlatform("windows")]
internal partial interface IShellItem
{
    /// <summary>Binds to a handler of the item. It is never called, and holds the slot.</summary>
    /// <param name="bindContext">The bind context.</param>
    /// <param name="handler">The handler kind.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="result">Receives the interface.</param>
    void BindToHandler(nint bindContext, in Guid handler, in Guid interfaceId, out nint result);

    /// <summary>Gets the item's parent. It is never called, and holds the slot.</summary>
    /// <param name="parent">Receives the parent.</param>
    void GetParent(out nint parent);

    /// <summary>Gets the item's name in a form.</summary>
    /// <param name="form">The SIGDN form.</param>
    /// <param name="name">Receives UTF-16 text that the caller frees with CoTaskMemFree.</param>
    void GetDisplayName(uint form, out nint name);

    /// <summary>Gets the item's attributes. It is never called, and holds the slot.</summary>
    /// <param name="mask">The attributes asked for.</param>
    /// <param name="attributes">Receives the attributes.</param>
    void GetAttributes(uint mask, out uint attributes);

    /// <summary>Compares with another item. It is never called, and holds the slot.</summary>
    /// <param name="other">The other item.</param>
    /// <param name="hint">How to compare.</param>
    /// <param name="order">Receives the order.</param>
    void Compare(nint other, uint hint, out int order);
}
