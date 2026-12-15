// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Why each public type of the platform and GPU libraries is not fuzzed with generated calls. Each one opens a native window, a GPU
/// device, a system dialog or a screen reader connection, so a generated call would open real windows and dialogs on the machine
/// running the tests, or fail for want of a display or GPU rather than for its input. Each reason names the tests that drive the type
/// against real or faked native services instead; the input those services send back is fuzzed through the parsers that read it.
/// </summary>
[NativeApiLedger(typeof(LinuxPlatform))]
[NativeApiLedger(typeof(WindowsPlatform))]
[NativeApiLedger(typeof(VulkanRenderBackend))]
[NativeApiLedger(typeof(Direct3DRenderBackend))]
[NativeApiLedger(typeof(Direct3D12RenderBackend))]
[FuzzedElsewhere(typeof(LinuxAccessibility), "Connects to the session's AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.")]
[FuzzedElsewhere(typeof(AtSpiAccessibilityBridge), "Publishes a tree on the AT-SPI bus over D-Bus; AtSpiAccessibilityBridgeTests drives it against a private bus.")]
[FuzzedElsewhere(typeof(DBusErrorException), "The error a D-Bus call is answered with; DBusWireTests reads it from error replies, and DBusConnectionBusTests from a real bus.")]
[FuzzedElsewhere(typeof(DBusAddress), "Reads bus addresses from the environment; DBusPartsTests reads every Unix socket form and CsCheck escaped paths.")]
[FuzzedElsewhere(typeof(DBusAlignment), "Pads D-Bus values; DBusWireTests writes and reads every type through it with CsCheck.")]
[FuzzedElsewhere(typeof(DBusArrayStart), "Marks an array the writer is filling; DBusWireTests writes arrays and dictionaries of every type with CsCheck.")]
[FuzzedElsewhere(typeof(DBusConnection), "Talks to a bus over a Unix socket; DBusConnectionFakeBusTests drives it against a scripted bus and DBusConnectionBusTests against a private dbus-daemon.")]
[FuzzedElsewhere(typeof(DBusMatchRule), "Chooses signals; DBusPartsTests writes and fits rules, and DBusConnectionBusTests subscribes on a private dbus-daemon.")]
[FuzzedElsewhere(typeof(DBusMessage), "A message received from a bus; DBusWireTests reads CsCheck messages, cut-short ones and random bytes in both byte orders.")]
[FuzzedElsewhere(typeof(DBusMessageReader), "Reads D-Bus values; DBusWireTests reads and skips every type, cut short and at random, with CsCheck.")]
[FuzzedElsewhere(typeof(DBusMessageWriter), "Writes D-Bus messages; DBusWireTests writes every type with CsCheck and reads it back.")]
[FuzzedElsewhere(typeof(DBusMethodHandler), "Serves an object path; DBusPartsTests checks the paths it serves and DBusConnectionBusTests calls it on a private dbus-daemon.")]
[FuzzedElsewhere(typeof(DBusOutgoingMessage), "A written message waiting to be sent; DBusWireTests and DBusConnectionBusTests send them.")]
[FuzzedElsewhere(typeof(DBusProtocol), "The names of the bus and its errors; DBusConnectionBusTests calls the bus and reads its errors.")]
[FuzzedElsewhere(typeof(DBusRequest), "A call made to a served object; DBusConnectionBusTests answers calls on a private dbus-daemon, and DBusPartsTests a call that wants no reply.")]
[FuzzedElsewhere(typeof(DBusSignalSubscription), "Receives signals; DBusConnectionBusTests subscribes on a private dbus-daemon and DBusPartsTests ends one.")]
[FuzzedElsewhere(typeof(DBusSocket), "A Unix socket to a bus; DBusConnectionFakeBusTests signs in and fails against a scripted bus, and DBusPartsTests reads message lengths.")]
[FuzzedElsewhere(typeof(SessionBus), "Connects to the session bus; SessionBusTests connects to a private dbus-daemon and to dead and missing addresses.")]
[FuzzedElsewhere(typeof(Platform.Linux.Disposal), "Keeps or disposes a value as a test says; DisposalTests checks both.")]
[FuzzedElsewhere(typeof(EventWake), "Wakes a poll loop through an eventfd; EventWakeTests signals and waits on it.")]
[FuzzedElsewhere(typeof(FileUris), "Reads dropped file lists; X11FileDropTests and WaylandClipboardTests read them from real drops.")]
[FuzzedElsewhere(typeof(FramePresentation), "Says whether a frame can be shown; FramePresentationTests checks each case.")]
[FuzzedElsewhere(typeof(NativeResult), "Turns a failed descriptor into an exception; NativeResultTests checks both results.")]
[FuzzedElsewhere(typeof(PortalFileChooser), "Asks the desktop portal for files over D-Bus; PortalFileChooserTests drives it against a fake portal on a private bus.")]
[FuzzedElsewhere(typeof(WheelStep), "One step of a wheel; WaylandWindowInputTests and X11InputTests read wheel events into it.")]
[FuzzedElsewhere(typeof(AtSpiAccessibleMethods), "Answers the Accessible interface; AtSpiAccessibleMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiActionMethods), "Answers the Action interface; AtSpiActionMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiApplicationMethods), "Answers the Application interface; AtSpiTextMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiAttributes), "Writes element attributes; AtSpiAccessibleMethodsTests reads them over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiCall), "One request to one element; every AT-SPI method test answers calls through it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiChanges), "Turns tree changes into AT-SPI signals; AtSpiChangesTests receives them over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiComponentMethods), "Answers the Component interface; AtSpiComponentMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiDispatcher), "Routes calls to interfaces; AtSpiWireTests and the AT-SPI method tests call it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiDocumentMethods), "Answers the Document interface; AtSpiTextMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiEmitter), "Sends AT-SPI signals; AtSpiChangesTests receives them over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiGeometry), "Measures elements in each coordinate space; AtSpiGeometryTests checks each space and a loop of parents.")]
[FuzzedElsewhere(typeof(AtSpiInterfaces), "Lists an element's interfaces; AtSpiInterfacesTests checks each role.")]
[FuzzedElsewhere(typeof(AtSpiIntrospection), "Describes objects for introspection; AtSpiIntrospectionTests reads the descriptions.")]
[FuzzedElsewhere(typeof(AtSpiMember), "Names one interface member; AtSpiWireTests calls members through it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiNames), "The AT-SPI bus names and paths; AtSpiServerTests and the AT-SPI method tests call them over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiObjectHandler), "Serves element paths on a bus; AtSpiWireTests and AtSpiHandlerHarness serve them on a private bus.")]
[FuzzedElsewhere(typeof(AtSpiPaths), "Writes and reads element paths; AtSpiPathsTests round-trips them.")]
[FuzzedElsewhere(typeof(AtSpiRoles), "Maps roles to AT-SPI numbers and names; AtSpiRolesTests checks every role.")]
[FuzzedElsewhere(typeof(AtSpiServer), "Connects to the accessibility bus; AtSpiServerTests and AtSpiRegistrationTests drive it against a private bus.")]
[FuzzedElsewhere(typeof(AtSpiSession), "One server's tree and names; the AT-SPI method tests answer calls through it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiStateMap), "Maps states to AT-SPI state bits; AtSpiStateMapTests checks every state.")]
[FuzzedElsewhere(typeof(AtSpiTextMethods), "Answers the Text interface; AtSpiTextMethodsTests calls it over a private bus.")]
[FuzzedElsewhere(typeof(AtSpiWire), "Writes AT-SPI values; AtSpiWireTests reads them back over a private bus.")]
[FuzzedElsewhere(typeof(Origin), "A corner in screen coordinates; AtSpiGeometryTests checks the corners it gives.")]
[FuzzedElsewhere(typeof(EvdevInput), "Maps evdev codes to keys and buttons; EvdevInputTests checks the codes.")]
[FuzzedElsewhere(typeof(WaylandClipboard), "Copies and pastes through a compositor; WaylandClipboardTests drives it against a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandConnection), "Talks to a compositor over a Unix socket; WaylandConnectionTests drives it against a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandCursorShapes), "Names pointer shapes in the cursor shape protocol; WaylandWindowTests sets them on a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandDmabufPool), "Shares GPU buffers with a compositor; WaylandDmabufPoolTests drives it against a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandGlobal), "One advertised global; WaylandWireTests reads them from a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandGlobals), "The globals a compositor advertised; WaylandWireTests reads them from a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandHeader), "The head of a Wayland message; WaylandMessageReaderTests and WaylandWireTests read them.")]
[FuzzedElsewhere(typeof(WaylandKeyboard), "Reads keyboard events; WaylandKeyboardTests drives it with keymaps and keys.")]
[FuzzedElsewhere(typeof(WaylandMessageReader), "Reads Wayland events; WaylandMessageReaderTests reads valid and cut-short events.")]
[FuzzedElsewhere(typeof(WaylandMessageWriter), "Writes Wayland requests; WaylandWireTests reads them back through a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandObjects), "A window's protocol object ids; WaylandWindowTests checks them against a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandProtocol), "Wayland names and opcodes; WaylandWireTests and WaylandWindowTests speak them to a fake compositor.")]
[FuzzedElsewhere(typeof(WaylandShmPool), "Shares frame memory with a compositor; WaylandWindowFrameTests presents frames to a fake compositor.")]
[FuzzedElsewhere(typeof(XkbKeymap), "Reads XKB keymaps; XkbKeymapTests and XkbKeymapEdgeCaseTests read real and broken maps.")]
[FuzzedElsewhere(typeof(XkbTokens), "Splits XKB keymaps into words; XkbKeymapTests and XkbKeymapEdgeCaseTests read maps through it.")]
[FuzzedElsewhere(typeof(X11Clipboard), "The X11 clipboard; X11WindowClipboardTests copies and pastes against a private X server.")]
[FuzzedElsewhere(typeof(X11ClipboardAtoms), "The clipboard's atoms; X11WindowClipboardTests interns them on a private X server.")]
[FuzzedElsewhere(typeof(X11Display), "Opens and closes X server connections; X11WindowStateTests opens one on a private X server.")]
[FuzzedElsewhere(typeof(X11DropAtoms), "The drag and drop atoms; X11FileDropTests interns them on a private X server.")]
[FuzzedElsewhere(typeof(X11DropOffer), "A drag over the window; X11FileDropTests drags files onto a window on a private X server.")]
[FuzzedElsewhere(typeof(X11DropReply), "The answer to a drag; X11FileDropTests reads the answers on a private X server.")]
[FuzzedElsewhere(typeof(X11Drops), "Takes dropped files; X11FileDropTests and X11WindowDropTests drop files on a private X server.")]
[FuzzedElsewhere(typeof(X11ErrorHandler), "Catches X errors; X11WindowStateTests and X11PropertyTests cause errors on a private X server.")]
[FuzzedElsewhere(typeof(X11EventReader), "Reads X events; X11WindowEventTests and X11InputTests send events on a private X server.")]
[FuzzedElsewhere(typeof(X11Ids), "A window's X ids; X11WindowStateTests draws through them on a private X server.")]
[FuzzedElsewhere(typeof(X11Input), "Maps X keys and buttons; X11InputTests checks the codes.")]
[FuzzedElsewhere(typeof(X11Property), "Reads and writes window properties; X11PropertyTests drives it on a private X server.")]
[FuzzedElsewhere(typeof(X11PropertyValue), "A property's value; X11PropertyTests reads them on a private X server.")]
[FuzzedElsewhere(typeof(X11Resources), "Reads X resources such as the screen's scale; X11ResourcesTests checks the values.")]
[FuzzedElsewhere(typeof(X11WindowState), "Changes window states; X11WindowStateTests changes them on a private X server.")]
[FuzzedElsewhere(typeof(LinuxPlatform), $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.")]
[FuzzedElsewhere(typeof(LinuxWindows), $"{OpensWindows}; LinuxWindowsTests opens them against a private X server and a fake Wayland compositor.")]
[FuzzedElsewhere(typeof(WaylandWindow), $"{OpensWindows}; the WaylandWindow tests drive it against FakeWaylandCompositor, and NativeInputFuzzTests reads any messages and key maps it sends.")]
[FuzzedElsewhere(typeof(X11Window), $"{OpensWindows}; the X11Window tests drive it against a private X server, and X11InputTests sends it each kind of input.")]
[FuzzedElsewhere(typeof(UiaAccessibilityBridge), "Answers UI Automation clients on Windows only; WindowsPlatformTests and UiaClient query it on Windows runners.")]
[FuzzedElsewhere(typeof(WindowsAccessibilityServer), "Hosts UI Automation providers for a Win32 window on Windows only; WindowsPlatformTests drives it on Windows runners.")]
[FuzzedElsewhere(typeof(CommonItemDialog), "Shows the Windows file dialog, which waits for a person; Win32DialogTests drives it with Win32DialogDriver on Windows runners.")]
[FuzzedElsewhere(typeof(Win32Window), $"{OpensWindows}; the Win32Window tests drive it on Windows runners, and Win32MessageReaderFuzzTests reads any messages.")]
[FuzzedElsewhere(typeof(UiaElements), "Holds the UI Automation providers of a tree; UiaElementsTests, UiaElementTests and UiaProviderTests serve scripted trees.")]
[FuzzedElsewhere(typeof(UiaErrors), "Makes the errors UI Automation expects; UiaElementTests.GoneElement_FailsEveryCall checks their codes.")]
[FuzzedElsewhere(typeof(UiaEvents), "Raises UI Automation events, which reach Windows; UiaEventsTests raises every change to a listening client on Windows runners.")]
[FuzzedElsewhere(typeof(UiaNavigation), "Walks a tree; UiaNavigationTests moves in every direction over scripted trees, including elements that have gone.")]
[FuzzedElsewhere(typeof(UiaPatterns), "Chooses the patterns an element offers; UiaPatternsTests and UiaProviderTests check each pattern against the element's actions.")]
[FuzzedElsewhere(typeof(UiaProperties), "Reads the properties of an element; UiaPropertiesTests and UiaProviderTests check every property and state.")]
[FuzzedElsewhere(typeof(UiaRect), "The bounds a provider gives UI Automation; UiaElementTests reads them from scripted elements.")]
[FuzzedElsewhere(typeof(UiaRoles), "Maps roles to UI Automation numbers; UiaRolesFuzzTests maps any role, landmark name and heading level.")]
[FuzzedElsewhere(typeof(UiaWindowHook), $"{OpensWindows}; UiaWindowHookTests and WindowsAccessibilityServerTests hook real windows on Windows runners.")]
[FuzzedElsewhere(typeof(FileTypes), "Hands file kinds to the Windows file dialog, which waits for a person; Win32DialogTests offers them through Win32DialogDriver on Windows runners.")]
[FuzzedElsewhere(typeof(Win32Clipboard), $"{OpensWindows}; Win32WindowLifecycleTests round-trips text and refuses a held clipboard on Windows runners.")]
[FuzzedElsewhere(typeof(Win32ClipboardMemory), "Allocates clipboard memory; Win32WindowLifecycleTests replaces each call with Win32ClipboardStandIns to make it fail.")]
[FuzzedElsewhere(typeof(Win32ColorChooser), "Shows the Windows colour dialog, which waits for a person; Win32DialogTests.ColorChooser_GivesTheColourOrNothing drives it on Windows runners.")]
[FuzzedElsewhere(typeof(Win32Cursors), $"{OpensWindows}; Win32CursorsTests maps every cursor and checks the native structures, and Win32CursorsModifiersTests reads the keys down.")]
[FuzzedElsewhere(typeof(Win32Drops), $"{OpensWindows}; Win32WindowMessageTests.DroppedFiles_AreReported drops files on a real window on Windows runners.")]
[FuzzedElsewhere(typeof(Win32FullScreen), $"{OpensWindows}; Win32WindowLifecycleTests.FullScreen_EntersAndLeaves and Win32FullScreenTests drive it on Windows runners.")]
[FuzzedElsewhere(typeof(Win32GpuBackends), $"{NeedsGpu} on Windows; Win32GpuBackendsTests starts every preference for a real window.")]
[FuzzedElsewhere(typeof(Win32Input), "Reads Windows key codes; Win32InputFuzzTests reads any virtual key and any key state word.")]
[FuzzedElsewhere(typeof(Win32MessageBox), "Shows the Windows message box, which waits for a person; Win32DialogTests.MessageBox_GivesTheButtonPressed drives it on Windows runners.")]
[FuzzedElsewhere(typeof(Win32MessageReader), "Reads window messages; Win32MessageReaderFuzzTests reads any message with any parameters.")]
[FuzzedElsewhere(typeof(Win32Placement), $"{OpensWindows}; Win32WindowLifecycleTests.FullScreen_EntersAndLeaves keeps and restores it on Windows runners.")]
[FuzzedElsewhere(typeof(Win32WindowSize), $"{OpensWindows}; Win32WindowLifecycleTests.Window_TakesItsCommands resizes a real window on Windows runners.")]
[FuzzedElsewhere(typeof(WindowsPlatform), $"{OpensWindows}; WindowsPlatformTests opens them on Windows runners.")]
[FuzzedElsewhere(typeof(DmabufFrame), "Data handed between a Wayland window and the Vulkan backend, with no code of its own; VulkanDmabufChainTests passes real frames.")]
[FuzzedElsewhere(typeof(VulkanContext), $"{NeedsGpu}; VulkanContextTests opens it where a Vulkan driver exists, including a software one.")]
[FuzzedElsewhere(typeof(VulkanRenderBackend), $"{NeedsGpu}; VulkanRenderBackendTests checks every draw against the CPU backend through GpuBackendChecks.")]
[FuzzedElsewhere(typeof(Direct3DRenderBackend), $"{NeedsGpu} on Windows; Direct3DRenderBackendTests checks its draws against the CPU backend.")]
[FuzzedElsewhere(typeof(Direct3D12RenderBackend), $"{NeedsGpu} on Windows; Direct3D12RenderBackendTests checks its draws against the CPU backend.")]
[FuzzedElsewhere(typeof(BlitSize), $"{VulkanFrame}; VulkanSwapchainTests presents frames through a blit across resizes.")]
[FuzzedElsewhere(typeof(DmabufCalls), "Calls the driver to make and share images; DmabufStandIns replaces each call, and VulkanDmabufFailureTests refuses every step in turn.")]
[FuzzedElsewhere(typeof(DmabufRequest), "Carries a Vulkan context to the dmabuf calls; VulkanDmabufFailureTests makes requests through stand-in calls.")]
[FuzzedElsewhere(typeof(GpuExtensions), "Read from a driver's extension list; VulkanGpuChoiceTests.ReadExtensions_NeedsBothDmabufExtensions and AnyReport_IsReadWithoutFailing read any report.")]
[FuzzedElsewhere(typeof(GpuSelection), "Made from a driver's report; VulkanGpuChoiceTests ranks and describes GPUs, and AnyReport_IsReadWithoutFailing reads any report.")]
[FuzzedElsewhere(typeof(ImageTransition), $"{VulkanFrame}; VulkanCommandsTests records image barriers on a real command buffer.")]
[FuzzedElsewhere(typeof(QuadPush), $"{VulkanFrame}; VulkanRenderBackendTests checks every quad against the CPU backend.")]
[FuzzedElsewhere(typeof(ReadTransitions), $"{VulkanFrame}; VulkanCommandsTests records the copy that reads a frame back.")]
[FuzzedElsewhere(typeof(VulkanBuffer), $"{VulkanFrame}; VulkanRenderBackendTests uploads tiles and reads frames through its buffers.")]
[FuzzedElsewhere(typeof(VulkanColor), "Converts colours for the shaders; VulkanDrawOpTests checks equality across every part.")]
[FuzzedElsewhere(typeof(VulkanCommands), $"{VulkanFrame}; VulkanCommandsTests records a copy and waits for it to finish.")]
[FuzzedElsewhere(typeof(VulkanDescriptors), $"{VulkanFrame}; VulkanRenderBackendTests samples tiles through its descriptor sets.")]
[FuzzedElsewhere(typeof(VulkanDmabufChain), $"{VulkanFrame}; VulkanDmabufChainTests sends frames to a compositor and VulkanDmabufFailureTests refuses each step.")]
[FuzzedElsewhere(typeof(VulkanDrawOp), "One recorded draw; VulkanDrawOpTests checks equality across every part.")]
[FuzzedElsewhere(typeof(VulkanFrameCommands), $"{VulkanFrame}; VulkanCommandsTests records and submits a frame's commands.")]
[FuzzedElsewhere(typeof(VulkanFramePass), $"{VulkanFrame}; VulkanRenderBackendTests draws every operation through it and compares the CPU backend.")]
[FuzzedElsewhere(typeof(VulkanFrameRecorder), $"{VulkanFrame}; VulkanRenderBackendTests and VulkanKeptFrameTests record frames through it.")]
[FuzzedElsewhere(typeof(VulkanFrameResources), $"{VulkanFrame}; VulkanRenderBackendTests resizes frames to nothing and back.")]
[FuzzedElsewhere(typeof(VulkanFrameTarget), $"{VulkanFrame}; VulkanDmabufFailureTests skips frames that do not fit.")]
[FuzzedElsewhere(typeof(VulkanImage), $"{VulkanFrame}; VulkanCommandsTests copies between real images.")]
[FuzzedElsewhere(typeof(VulkanLayer), $"{VulkanFrame}; VulkanFrameSequenceFuzzTests draws generated frames that fade and resize against the CPU backend.")]
[FuzzedElsewhere(typeof(VulkanMemory), "Picks a memory type; VulkanGpuChoiceTests.FindType_TakesTheFirstFittingType and DmabufStandIns use it.")]
[FuzzedElsewhere(typeof(VulkanPipelineParts), $"{VulkanFrame}; VulkanContextTests.DriverAcceptsThePipelines builds every pipeline.")]
[FuzzedElsewhere(typeof(VulkanPipelineState), $"{VulkanFrame}; VulkanContextTests.DriverAcceptsThePipelines builds every pipeline.")]
[FuzzedElsewhere(typeof(VulkanPipelines), $"{VulkanFrame}; VulkanContextTests.DriverAcceptsThePipelines has the driver accept them.")]
[FuzzedElsewhere(typeof(VulkanRetired), "GPU objects waiting to be freed; VulkanDrawOpTests releases tiles into the queue.")]
[FuzzedElsewhere(typeof(VulkanShaderCode), $"{VulkanFrame}; VulkanContextTests.DriverAcceptsThePipelines has the driver load every shader.")]
[FuzzedElsewhere(typeof(VulkanSurfaceFactory), $"{VulkanFrame}; VulkanRenderBackendTests makes every tile through it.")]
[FuzzedElsewhere(typeof(VulkanSwapchain), $"{OpensWindows}; VulkanSwapchainTests presents to real windows across resizes.")]
[FuzzedElsewhere(typeof(VulkanTileSurface), "A tile's pixels and GPU image; VulkanDrawOpTests.Tile_ReportsItsByteSize and VulkanRenderBackendTests upload tiles.")]
[FuzzedElsewhere(typeof(Direct3DDevice), $"{NeedsGpu} on Windows; Direct3DDeviceTests reads frames without a window and presents to one.")]
[FuzzedElsewhere(typeof(Direct3DFramePass), $"{Direct3DFrame}; Direct3DRenderBackendTests draws every operation through it.")]
[FuzzedElsewhere(typeof(Direct3DPipeline), $"{Direct3DFrame}; Direct3DRenderBackendTests draws with every shader and sampler.")]
[FuzzedElsewhere(typeof(Direct3DRetired), $"{Direct3DFrame}; Direct3DRenderBackendTests frees tiles after their frames.")]
[FuzzedElsewhere(typeof(Direct3DSurfaceFactory), $"{Direct3DFrame}; Direct3DRenderBackendTests makes every tile through it.")]
[FuzzedElsewhere(typeof(Direct3DTileSurface), $"{Direct3DFrame}; Direct3DRenderBackendTests.TileViewRefusalIsReported uploads tiles.")]
[FuzzedElsewhere(typeof(Direct3D12Device), $"{NeedsGpu} on Windows; Direct3D12DeviceTests reads frames without a window, presents to one and fails fences.")]
[FuzzedElsewhere(typeof(Direct3D12FramePass), $"{Direct3D12Frame}; Direct3D12RenderBackendTests draws every operation through it.")]
[FuzzedElsewhere(typeof(Direct3D12Pipeline), $"{Direct3D12Frame}; Direct3D12RenderBackendTests draws with every shader and sampler.")]
[FuzzedElsewhere(typeof(Direct3D12Retired), $"{Direct3D12Frame}; Direct3D12RenderBackendTests frees tiles after their frames.")]
[FuzzedElsewhere(typeof(Direct3D12SurfaceFactory), $"{Direct3D12Frame}; Direct3D12RenderBackendTests makes every tile through it.")]
[FuzzedElsewhere(typeof(Direct3D12TextureCopy), $"{Direct3D12Frame}; Direct3D12RenderBackendTests reads every frame back through it.")]
[FuzzedElsewhere(typeof(Direct3D12Textures), $"{Direct3D12Frame}; Direct3D12RenderBackendTests uploads every tile through it.")]
[FuzzedElsewhere(typeof(Direct3D12TileSurface), $"{Direct3D12Frame}; Direct3D12RenderBackendTests uploads tiles and redraws them after a resize.")]
[FuzzedElsewhere(typeof(Direct3D12UploadBuffer), $"{Direct3D12Frame}; Direct3D12RenderBackendTests uploads every tile through it.")]
internal static partial class NativeLedger
{
    /// <summary>Why a type that opens a native window is not fuzzed.</summary>
    private const string OpensWindows = "Opens native windows on the machine running the tests";

    /// <summary>Why a GPU backend is not fuzzed.</summary>
    private const string NeedsGpu = "Renders through a GPU device, which most test machines lack";

    /// <summary>Why a part of the Vulkan backend's frame is not fuzzed.</summary>
    private const string VulkanFrame = "Part of the Vulkan backend's frame, which needs a Vulkan device";

    /// <summary>Why a part of the Direct3D 11 backend's frame is not fuzzed.</summary>
    private const string Direct3DFrame = "Part of the Direct3D 11 backend's frame, which needs a Direct3D device on Windows";

    /// <summary>Why a part of the Direct3D 12 backend's frame is not fuzzed.</summary>
    private const string Direct3D12Frame = "Part of the Direct3D 12 backend's frame, which needs a Direct3D 12 device on Windows";
}
