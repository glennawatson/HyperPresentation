// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Shows why the public types of the platform and GPU libraries are not fuzzed with generated calls. Each one opens a native window, a
/// GPU device, a system dialog or a screen reader connection, so a generated call would open real windows and dialogs on the machine
/// running the tests, or fail for want of a display or GPU rather than for its input. Each reason names the tests that drive the type
/// against real or faked native services instead; the input those services send back is fuzzed through the parsers that read it.
/// </summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Why a type that opens a native window is not fuzzed.</summary>
    private const string OpensWindows = "Opens native windows on the machine running the tests";

    /// <summary>Why a GPU backend is not fuzzed.</summary>
    private const string NeedsGpu = "Renders through a GPU device, which most test machines lack";

    /// <summary>Gets the reason each public type is not fuzzed, by library.</summary>
    private static Dictionary<Assembly, Dictionary<Type, string>> Reasons { get; } = new()
    {
        [typeof(LinuxPlatform).Assembly] = new()
        {
            [typeof(LinuxAccessibility)] = "Connects to the session's AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.",
            [typeof(AtSpiAccessibilityBridge)] = "Publishes a tree on the AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.",
            [typeof(DBusErrorException)] = "The error a D-Bus call is answered with; DBusWireTests reads it from error replies, and DBusConnectionBusTests from a real bus.",
            [typeof(DBusAddress)] = "Reads bus addresses from the environment; DBusPartsTests reads every Unix socket form and CsCheck escaped paths.",
            [typeof(DBusAlignment)] = "Pads D-Bus values; DBusWireTests writes and reads every type through it with CsCheck.",
            [typeof(DBusArrayStart)] = "Marks an array the writer is filling; DBusWireTests writes arrays and dictionaries of every type with CsCheck.",
            [typeof(DBusConnection)] = "Talks to a bus over a Unix socket; DBusConnectionFakeBusTests drives it against a scripted bus and DBusConnectionBusTests against a private dbus-daemon.",
            [typeof(DBusMatchRule)] = "Chooses signals; DBusPartsTests writes and fits rules, and DBusConnectionBusTests subscribes on a private dbus-daemon.",
            [typeof(DBusMessage)] = "A message received from a bus; DBusWireTests reads CsCheck messages, cut-short ones and random bytes in both byte orders.",
            [typeof(DBusMessageReader)] = "Reads D-Bus values; DBusWireTests reads and skips every type, cut short and at random, with CsCheck.",
            [typeof(DBusMessageWriter)] = "Writes D-Bus messages; DBusWireTests writes every type with CsCheck and reads it back.",
            [typeof(DBusMethodHandler)] = "Serves an object path; DBusPartsTests checks the paths it serves and DBusConnectionBusTests calls it on a private dbus-daemon.",
            [typeof(DBusOutgoingMessage)] = "A written message waiting to be sent; DBusWireTests and DBusConnectionBusTests send them.",
            [typeof(DBusProtocol)] = "The names of the bus and its errors; DBusConnectionBusTests calls the bus and reads its errors.",
            [typeof(DBusRequest)] = "A call made to a served object; DBusConnectionBusTests answers calls on a private dbus-daemon, and DBusPartsTests a call that wants no reply.",
            [typeof(DBusSignalSubscription)] = "Receives signals; DBusConnectionBusTests subscribes on a private dbus-daemon and DBusPartsTests ends one.",
            [typeof(DBusSocket)] = "A Unix socket to a bus; DBusConnectionFakeBusTests signs in and fails against a scripted bus, and DBusPartsTests reads message lengths.",
            [typeof(SessionBus)] = "Connects to the session bus; SessionBusTests connects to a private dbus-daemon and to dead and missing addresses.",
            [typeof(Platform.Linux.Disposal)] = "Keeps or disposes a value as a test says; DisposalTests checks both.",
            [typeof(EventWake)] = "Wakes a poll loop through an eventfd; EventWakeTests signals and waits on it.",
            [typeof(FileUris)] = "Reads dropped file lists; X11FileDropTests and WaylandClipboardTests read them from real drops.",
            [typeof(FramePresentation)] = "Says whether a frame can be shown; FramePresentationTests checks each case.",
            [typeof(NativeResult)] = "Turns a failed descriptor into an exception; NativeResultTests checks both results.",
            [typeof(PortalFileChooser)] = "Asks the desktop portal for files over D-Bus; PortalFileChooserTests drives it against a fake portal on a private bus.",
            [typeof(WheelStep)] = "One step of a wheel; WaylandWindowInputTests and X11InputTests read wheel events into it.",
            [typeof(AtSpiAccessibleMethods)] = "Answers the Accessible interface; AtSpiAccessibleMethodsTests calls it over a private bus.",
            [typeof(AtSpiActionMethods)] = "Answers the Action interface; AtSpiActionMethodsTests calls it over a private bus.",
            [typeof(AtSpiApplicationMethods)] = "Answers the Application interface; AtSpiTextMethodsTests calls it over a private bus.",
            [typeof(AtSpiAttributes)] = "Writes element attributes; AtSpiAccessibleMethodsTests reads them over a private bus.",
            [typeof(AtSpiCall)] = "One request to one element; every AT-SPI method test answers calls through it over a private bus.",
            [typeof(AtSpiChanges)] = "Turns tree changes into AT-SPI signals; AtSpiChangesTests receives them over a private bus.",
            [typeof(AtSpiComponentMethods)] = "Answers the Component interface; AtSpiComponentMethodsTests calls it over a private bus.",
            [typeof(AtSpiDispatcher)] = "Routes calls to interfaces; AtSpiWireTests and the AT-SPI method tests call it over a private bus.",
            [typeof(AtSpiDocumentMethods)] = "Answers the Document interface; AtSpiTextMethodsTests calls it over a private bus.",
            [typeof(AtSpiEmitter)] = "Sends AT-SPI signals; AtSpiChangesTests receives them over a private bus.",
            [typeof(AtSpiGeometry)] = "Measures elements in each coordinate space; AtSpiGeometryTests checks each space and a loop of parents.",
            [typeof(AtSpiInterfaces)] = "Lists an element's interfaces; AtSpiInterfacesTests checks each role.",
            [typeof(AtSpiIntrospection)] = "Describes objects for introspection; AtSpiIntrospectionTests reads the descriptions.",
            [typeof(AtSpiMember)] = "Names one interface member; AtSpiWireTests calls members through it over a private bus.",
            [typeof(AtSpiNames)] = "The AT-SPI bus names and paths; AtSpiServerTests and the AT-SPI method tests call them over a private bus.",
            [typeof(AtSpiObjectHandler)] = "Serves element paths on a bus; AtSpiWireTests and AtSpiHandlerHarness serve them on a private bus.",
            [typeof(AtSpiPaths)] = "Writes and reads element paths; AtSpiPathsTests round-trips them.",
            [typeof(AtSpiRoles)] = "Maps roles to AT-SPI numbers and names; AtSpiRolesTests checks every role.",
            [typeof(AtSpiServer)] = "Connects to the accessibility bus; AtSpiServerTests and AtSpiRegistrationTests drive it against a private bus.",
            [typeof(AtSpiSession)] = "One server's tree and names; the AT-SPI method tests answer calls through it over a private bus.",
            [typeof(AtSpiStateMap)] = "Maps states to AT-SPI state bits; AtSpiStateMapTests checks every state.",
            [typeof(AtSpiTextMethods)] = "Answers the Text interface; AtSpiTextMethodsTests calls it over a private bus.",
            [typeof(AtSpiWire)] = "Writes AT-SPI values; AtSpiWireTests reads them back over a private bus.",
            [typeof(Origin)] = "A corner in screen coordinates; AtSpiGeometryTests checks the corners it gives.",
            [typeof(EvdevInput)] = "Maps evdev codes to keys and buttons; EvdevInputTests checks the codes.",
            [typeof(WaylandClipboard)] = "Copies and pastes through a compositor; WaylandClipboardTests drives it against a fake compositor.",
            [typeof(WaylandConnection)] = "Talks to a compositor over a Unix socket; WaylandConnectionTests drives it against a fake compositor.",
            [typeof(WaylandCursorShapes)] = "Names pointer shapes in the cursor shape protocol; WaylandWindowTests sets them on a fake compositor.",
            [typeof(WaylandDmabufPool)] = "Shares GPU buffers with a compositor; WaylandDmabufPoolTests drives it against a fake compositor.",
            [typeof(WaylandGlobal)] = "One advertised global; WaylandWireTests reads them from a fake compositor.",
            [typeof(WaylandGlobals)] = "The globals a compositor advertised; WaylandWireTests reads them from a fake compositor.",
            [typeof(WaylandHeader)] = "The head of a Wayland message; WaylandMessageReaderTests and WaylandWireTests read them.",
            [typeof(WaylandKeyboard)] = "Reads keyboard events; WaylandKeyboardTests drives it with keymaps and keys.",
            [typeof(WaylandMessageReader)] = "Reads Wayland events; WaylandMessageReaderTests reads valid and cut-short events.",
            [typeof(WaylandMessageWriter)] = "Writes Wayland requests; WaylandWireTests reads them back through a fake compositor.",
            [typeof(WaylandObjects)] = "A window's protocol object ids; WaylandWindowTests checks them against a fake compositor.",
            [typeof(WaylandProtocol)] = "Wayland names and opcodes; WaylandWireTests and WaylandWindowTests speak them to a fake compositor.",
            [typeof(WaylandShmPool)] = "Shares frame memory with a compositor; WaylandWindowFrameTests presents frames to a fake compositor.",
            [typeof(XkbKeymap)] = "Reads XKB keymaps; XkbKeymapTests and XkbKeymapEdgeCaseTests read real and broken maps.",
            [typeof(XkbTokens)] = "Splits XKB keymaps into words; XkbKeymapTests and XkbKeymapEdgeCaseTests read maps through it.",
            [typeof(X11Clipboard)] = "The X11 clipboard; X11WindowClipboardTests copies and pastes against a private X server.",
            [typeof(X11ClipboardAtoms)] = "The clipboard's atoms; X11WindowClipboardTests interns them on a private X server.",
            [typeof(X11Display)] = "Opens and closes X server connections; X11WindowStateTests opens one on a private X server.",
            [typeof(X11DropAtoms)] = "The drag and drop atoms; X11FileDropTests interns them on a private X server.",
            [typeof(X11DropOffer)] = "A drag over the window; X11FileDropTests drags files onto a window on a private X server.",
            [typeof(X11DropReply)] = "The answer to a drag; X11FileDropTests reads the answers on a private X server.",
            [typeof(X11Drops)] = "Takes dropped files; X11FileDropTests and X11WindowDropTests drop files on a private X server.",
            [typeof(X11ErrorHandler)] = "Catches X errors; X11WindowStateTests and X11PropertyTests cause errors on a private X server.",
            [typeof(X11EventReader)] = "Reads X events; X11WindowEventTests and X11InputTests send events on a private X server.",
            [typeof(X11Ids)] = "A window's X ids; X11WindowStateTests draws through them on a private X server.",
            [typeof(X11Input)] = "Maps X keys and buttons; X11InputTests checks the codes.",
            [typeof(X11Property)] = "Reads and writes window properties; X11PropertyTests drives it on a private X server.",
            [typeof(X11PropertyValue)] = "A property's value; X11PropertyTests reads them on a private X server.",
            [typeof(X11Resources)] = "Reads X resources such as the screen's scale; X11ResourcesTests checks the values.",
            [typeof(X11WindowState)] = "Changes window states; X11WindowStateTests changes them on a private X server.",
            [typeof(LinuxPlatform)] = $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.",
            [typeof(LinuxWindows)] = $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.",
            [typeof(WaylandWindow)] = $"{OpensWindows}; the WaylandWindow tests drive it against FakeWaylandCompositor, and NativeInputFuzzTests reads any messages and key maps it sends.",
            [typeof(X11Window)] = $"{OpensWindows}; the X11Window tests drive it against a private X server, and X11InputTests sends it each kind of input.",
        },
        [typeof(WindowsPlatform).Assembly] = new()
        {
            [typeof(UiaAccessibilityBridge)] = "Answers UI Automation clients on Windows only; WindowsPlatformTests and UiaClient query it on Windows runners.",
            [typeof(WindowsAccessibilityServer)] = "Hosts UI Automation providers for a Win32 window on Windows only; WindowsPlatformTests drives it on Windows runners.",
            [typeof(CommonItemDialog)] = "Shows the Windows file dialog, which waits for a person; Win32DialogTests drives it with Win32DialogDriver on Windows runners.",
            [typeof(Win32Window)] = $"{OpensWindows}; the Win32Window tests drive it on Windows runners, and Win32MessageReaderFuzzTests reads any messages.",
            [typeof(WindowsPlatform)] = $"{OpensWindows}; WindowsPlatformTests opens them on Windows runners.",
        },
        [typeof(VulkanRenderBackend).Assembly] = new()
        {
            [typeof(DmabufFrame)] = "Data handed between a Wayland window and the Vulkan backend, with no code of its own; VulkanDmabufChainTests passes real frames.",
            [typeof(VulkanContext)] = $"{NeedsGpu}; VulkanContextTests opens it where a Vulkan driver exists, including a software one.",
            [typeof(VulkanRenderBackend)] = $"{NeedsGpu}; VulkanRenderBackendTests checks every draw against the CPU backend through GpuBackendChecks.",
        },
        [typeof(Direct3DRenderBackend).Assembly] = new() { [typeof(Direct3DRenderBackend)] = $"{NeedsGpu} on Windows; Direct3DRenderBackendTests checks its draws against the CPU backend." },
        [typeof(Direct3D12RenderBackend).Assembly] = new() { [typeof(Direct3D12RenderBackend)] = $"{NeedsGpu} on Windows; Direct3D12RenderBackendTests checks its draws against the CPU backend." },
    };

    /// <summary>Verifies that every public type of the platform and GPU libraries has a reason, and every reason a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryNativeType_HasAReason()
    {
        using (Assert.Multiple())
        {
            foreach (var (library, reasons) in Reasons)
            {
                await Assert.That(NativeApiLedger.Unlisted(library, reasons)).IsEmpty();
                await Assert.That(NativeApiLedger.Stale(library, reasons)).IsEmpty();
            }
        }
    }
}
