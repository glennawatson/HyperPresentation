// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>The <c>IShellItemArray</c> interface, which holds the files a dialog returned.</summary>
/// <remarks>Internal: it mirrors a Windows COM interface that only the Shell dialogs use, so exposing it would fix the interop layout.</remarks>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("B63EA76D-1F85-456F-A19C-48159EFA858B")]
[SupportedOSPlatform("windows")]
internal partial interface IShellItemArray
{
    /// <summary>Binds to a handler of the array. It is never called, and holds the slot.</summary>
    /// <param name="bindContext">The bind context.</param>
    /// <param name="handler">The handler kind.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="result">Receives the interface.</param>
    void BindToHandler(nint bindContext, in Guid handler, in Guid interfaceId, out nint result);

    /// <summary>Gets the property store. It is never called, and holds the slot.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="result">Receives the interface.</param>
    void GetPropertyStore(uint flags, in Guid interfaceId, out nint result);

    /// <summary>Gets the property description list. It is never called, and holds the slot.</summary>
    /// <param name="key">The property key.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="result">Receives the interface.</param>
    void GetPropertyDescriptionList(nint key, in Guid interfaceId, out nint result);

    /// <summary>Gets the attributes. It is never called, and holds the slot.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="mask">The attributes asked for.</param>
    /// <param name="attributes">Receives the attributes.</param>
    void GetAttributes(uint flags, uint mask, out uint attributes);

    /// <summary>Gets the number of items.</summary>
    /// <param name="count">Receives the count.</param>
    void GetCount(out uint count);

    /// <summary>Gets one item.</summary>
    /// <param name="index">The item number.</param>
    /// <returns>The item, which the caller releases.</returns>
    IShellItem GetItemAt(uint index);
}
