// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>The bus names, object paths, interface names and member names of the AT-SPI2 protocol that the server speaks.</summary>
public static class AtSpiNames
{
    /// <summary>The service on the session bus that gives out the address of the accessibility bus.</summary>
    public static readonly string BusService = "org.a11y.Bus";

    /// <summary>The object on the session bus that gives out the address of the accessibility bus.</summary>
    public static readonly string BusPath = "/org/a11y/bus";

    /// <summary>The interface that gives out the address.</summary>
    public static readonly string BusInterface = "org.a11y.Bus";

    /// <summary>The method that returns the accessibility bus address.</summary>
    public static readonly string GetAddressMethod = "GetAddress";

    /// <summary>The interface with the switches that say a screen reader is in use.</summary>
    public static readonly string StatusInterface = "org.a11y.Status";

    /// <summary>The property that is true when assistive technologies are enabled.</summary>
    public static readonly string IsEnabledProperty = "IsEnabled";

    /// <summary>The property that is true when a screen reader is running.</summary>
    public static readonly string ScreenReaderEnabledProperty = "ScreenReaderEnabled";

    /// <summary>The well known name of the registry daemon on the accessibility bus.</summary>
    public static readonly string RegistryService = "org.a11y.atspi.Registry";

    /// <summary>The prefix of every accessible object's path.</summary>
    public static readonly string ObjectPrefix = "/org/a11y/atspi/accessible";

    /// <summary>The path of the application object, the root of the tree.</summary>
    public static readonly string RootPath = "/org/a11y/atspi/accessible/root";

    /// <summary>The path that stands for no object.</summary>
    public static readonly string NullPath = "/org/a11y/atspi/null";

    /// <summary>The segment of the root's path.</summary>
    public static readonly string RootSegment = "root";

    /// <summary>The interface that lets an application attach itself to the registry's tree.</summary>
    public static readonly string SocketInterface = "org.a11y.atspi.Socket";

    /// <summary>The method that attaches an application.</summary>
    public static readonly string EmbedMethod = "Embed";

    /// <summary>The interface every accessible object has.</summary>
    public static readonly string AccessibleInterface = "org.a11y.atspi.Accessible";

    /// <summary>The interface of the application object.</summary>
    public static readonly string ApplicationInterface = "org.a11y.atspi.Application";

    /// <summary>The interface of objects that have a place and size.</summary>
    public static readonly string ComponentInterface = "org.a11y.atspi.Component";

    /// <summary>The interface of objects that can do something when activated.</summary>
    public static readonly string ActionInterface = "org.a11y.atspi.Action";

    /// <summary>The interface of objects with text.</summary>
    public static readonly string TextInterface = "org.a11y.atspi.Text";

    /// <summary>The interface of documents.</summary>
    public static readonly string DocumentInterface = "org.a11y.atspi.Document";

    /// <summary>The interface of an element set to a number.</summary>
    public static readonly string ValueInterface = "org.a11y.atspi.Value";

    /// <summary>The standard properties interface.</summary>
    public static readonly string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>The signal interface for object events.</summary>
    public static readonly string ObjectEventInterface = "org.a11y.atspi.Event.Object";

    /// <summary>The signal interface for window events.</summary>
    public static readonly string WindowEventInterface = "org.a11y.atspi.Event.Window";

    /// <summary>The signal interface for focus events.</summary>
    public static readonly string FocusEventInterface = "org.a11y.atspi.Event.Focus";

    /// <summary>The signal member for a change of an object's property.</summary>
    public static readonly string PropertyChangeSignal = "PropertyChange";

    /// <summary>The signal that has a screen reader speak a message.</summary>
    public static readonly string AnnouncementSignal = "Announcement";

    /// <summary>The signal member for a change of an object's state.</summary>
    public static readonly string StateChangedSignal = "StateChanged";

    /// <summary>The signal member for children being added or removed.</summary>
    public static readonly string ChildrenChangedSignal = "ChildrenChanged";

    /// <summary>The signal member for the caret moving.</summary>
    public static readonly string TextCaretMovedSignal = "TextCaretMoved";

    /// <summary>The signal member for text being inserted or deleted.</summary>
    public static readonly string TextChangedSignal = "TextChanged";

    /// <summary>The signal that says the selected text changed.</summary>
    public static readonly string TextSelectionChangedSignal = "TextSelectionChanged";

    /// <summary>The signal member for a window becoming active.</summary>
    public static readonly string ActivateSignal = "Activate";

    /// <summary>The signal member for a window no longer being active.</summary>
    public static readonly string DeactivateSignal = "Deactivate";

    /// <summary>The signal member for the keyboard focus arriving.</summary>
    public static readonly string FocusSignal = "Focus";

    /// <summary>The signature of an event signal: detail, two numbers, a value and a dictionary of properties.</summary>
    public static readonly string EventSignature = "siiva{sv}";

    /// <summary>The name of the application object's version property.</summary>
    public static readonly string VersionProperty = "Version";

    /// <summary>The application name the toolkit reports.</summary>
    public static readonly string ToolkitName = "HyperPresentation";

    /// <summary>The version of the AT-SPI protocol the server follows.</summary>
    public static readonly string ProtocolVersion = "2.1";
}
