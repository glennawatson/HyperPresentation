// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows;

/// <summary>Source generated entry points of the COM, Shell and UI Automation APIs the Windows platform layer uses, all part of Windows itself.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>Native <c>CoInitializeEx</c>.</summary>
    /// <param name="reserved">Must be null.</param>
    /// <param name="flags">The threading model.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    internal static partial int CoInitializeEx(nint reserved, uint flags);

    /// <summary>Native <c>CoUninitialize</c>.</summary>
    [LibraryImport("ole32.dll", EntryPoint = "CoUninitialize")]
    internal static partial void CoUninitialize();

    /// <summary>Native <c>CoCreateInstance</c>.</summary>
    /// <param name="classId">The class.</param>
    /// <param name="outer">The aggregating object, or 0.</param>
    /// <param name="context">Where the object runs.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="instance">Receives the interface.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    internal static partial int CoCreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);

    /// <summary>Creates a Shell item for a starting directory.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="context">The optional bind context.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="item">Receives the Shell item.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(Shell32, EntryPoint = "SHCreateItemFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int CreateShellItem(string path, nint context, in Guid interfaceId, out nint item);

    /// <summary>Native <c>SystemParametersInfoW</c> for a setting that is a Boolean.</summary>
    /// <param name="action">The setting, such as <c>SPI_GETSCREENREADER</c>.</param>
    /// <param name="parameter">A number the setting may use.</param>
    /// <param name="value">Receives the setting's value.</param>
    /// <param name="flags">Whether to save a change; 0 when only reading.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SystemParametersInfoW")]
    internal static partial int SystemParametersInfo(uint action, uint parameter, out int value, uint flags);

    /// <summary>Gets a COM pointer to an object's interface, for the native functions that take one. The caller must release the pointer.</summary>
    /// <typeparam name="T">The COM interface.</typeparam>
    /// <param name="provider">The object.</param>
    /// <returns>The pointer, counted for the caller.</returns>
    /// <remarks>
    /// This method is unsafe because the generated COM marshaller hands the interface back as a raw pointer, which only this native layer
    /// may hold. It already uses the generated COM interop, <see cref="ComInterfaceMarshaller{T}"/>, but its <c>ConvertToUnmanaged</c>
    /// returns <c>void*</c>, so the cast to <c>nint</c> needs unsafe code. <c>StrategyBasedComWrappers</c> returns only the object's
    /// IUnknown, and picking one interface from it needs the interface's IID, which no generated-interop API exposes without <c>Type.GUID</c>.
    /// </remarks>
    internal static unsafe nint ComPointerOf<T>(T provider)
        where T : class
    {
        var pointer = (byte*)ComInterfaceMarshaller<T>.ConvertToUnmanaged(provider);
        return (nint)pointer;
    }

    /// <summary>Native <c>SetWindowSubclass</c>, which puts a procedure in front of a window's own, so it sees a message first.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="subclassId">A number that tells this subclass from others on the same procedure.</param>
    /// <param name="referenceData">A value passed back to the procedure.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "SetWindowSubclass")]
    internal static partial int SetWindowSubclass(nint window, nint procedure, nuint subclassId, nuint referenceData);

    /// <summary>Native <c>RemoveWindowSubclass</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="subclassId">The number it was added with.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "RemoveWindowSubclass")]
    internal static partial int RemoveWindowSubclass(nint window, nint procedure, nuint subclassId);

    /// <summary>Native <c>DefSubclassProc</c>, which passes a message on to the next procedure.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the window's own procedure.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "DefSubclassProc")]
    internal static partial nint DefSubclassProc(nint window, uint message, nuint wordParameter, nint longParameter);

    /// <summary>Native <c>UiaReturnRawElementProvider</c>, which answers a <c>WM_GETOBJECT</c> with a provider.</summary>
    /// <param name="window">The window.</param>
    /// <param name="wordParameter">The message's first parameter.</param>
    /// <param name="longParameter">The message's second parameter.</param>
    /// <param name="provider">The provider's <c>IRawElementProviderSimple</c>, or null to disconnect the window's providers.</param>
    /// <returns>The result to return from the message.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaReturnRawElementProvider")]
    internal static partial nint UiaReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider);

    /// <summary>Native <c>UiaHostProviderFromHwnd</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="provider">Receives the provider UI Automation makes for the window.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaHostProviderFromHwnd")]
    internal static partial int UiaHostProviderFromHwnd(nint window, out nint provider);

    /// <summary>Native <c>UiaClientsAreListening</c>.</summary>
    /// <returns>Nonzero when a client such as a screen reader has asked for events.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaClientsAreListening")]
    internal static partial int UiaClientsAreListening();

    /// <summary>Native <c>UiaRaiseAutomationEvent</c>.</summary>
    /// <param name="provider">The element's <c>IRawElementProviderSimple</c>.</param>
    /// <param name="eventId">The event.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseAutomationEvent")]
    internal static partial int UiaRaiseAutomationEvent(nint provider, int eventId);

    /// <summary>Native <c>UiaRaiseAutomationPropertyChangedEvent</c>.</summary>
    /// <param name="provider">The element's <c>IRawElementProviderSimple</c>.</param>
    /// <param name="propertyId">The property.</param>
    /// <param name="oldValue">The value before.</param>
    /// <param name="newValue">The value after.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseAutomationPropertyChangedEvent")]
    internal static partial int UiaRaiseAutomationPropertyChangedEvent(nint provider, int propertyId, Accessibility.Uia.ComVariant oldValue, Accessibility.Uia.ComVariant newValue);

    /// <summary>Native <c>UiaRaiseNotificationEvent</c>, which has a screen reader speak a message. Windows 10 version 1709 and later have it.</summary>
    /// <param name="provider">The element the message is about.</param>
    /// <param name="notificationKind">What kind of thing happened.</param>
    /// <param name="notificationProcessing">How the message joins the ones still waiting to be spoken.</param>
    /// <param name="displayString">The words, as a BSTR.</param>
    /// <param name="activityId">A name for the kind of message, as a BSTR.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseNotificationEvent")]
    internal static partial int UiaRaiseNotificationEvent(nint provider, int notificationKind, int notificationProcessing, nint displayString, nint activityId);

    /// <summary>Native <c>UiaRaiseStructureChangedEvent</c>.</summary>
    /// <param name="provider">The element whose children changed.</param>
    /// <param name="changeType">How they changed.</param>
    /// <param name="runtimeId">A pointer to the runtime identifier of the changed child, or null.</param>
    /// <param name="runtimeIdLength">The length of the identifier.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseStructureChangedEvent")]
    internal static partial int UiaRaiseStructureChangedEvent(nint provider, int changeType, nint runtimeId, int runtimeIdLength);

    /// <summary>Native <c>UiaGetReservedNotSupportedValue</c>, the value a provider returns for an attribute it does not support.</summary>
    /// <param name="value">Receives the object.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaGetReservedNotSupportedValue")]
    internal static partial int UiaGetReservedNotSupportedValue(out nint value);

    /// <summary>Native <c>SafeArrayCreateVector</c>.</summary>
    /// <param name="type">The element type, such as <c>VT_I4</c>.</param>
    /// <param name="lowerBound">The first index.</param>
    /// <param name="count">The number of elements.</param>
    /// <returns>The <c>SAFEARRAY</c>, or null.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayCreateVector")]
    internal static partial nint SafeArrayCreateVector(ushort type, int lowerBound, uint count);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of 32 bit integers.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The element.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutElement(nint array, in int index, in int element);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of 64 bit floats.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The element.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutElement(nint array, in int index, in double element);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of objects.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The object's pointer, which the array counts.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutUnknown(nint array, in int index, nint element);
}
