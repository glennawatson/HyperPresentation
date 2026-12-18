// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A Vulkan instance, the best GPU on the machine, a logical device and its graphics queue.</summary>
[DebuggerDisplay("VulkanContext: {DeviceName}")]
public sealed class VulkanContext : IDisposable
{
    /// <summary>The most GPUs the context looks at.</summary>
    private const int MaxDevices = 16;

    /// <summary>The most queue families the context looks at on one GPU.</summary>
    private const int MaxQueueFamilies = 32;

    /// <summary>The most extensions the context reads from one GPU.</summary>
    private const int MaxExtensions = 512;

    /// <summary>The queue priority of the one graphics queue.</summary>
    private const float QueuePriority = 1F;

    /// <summary>The number of device extensions needed to export a dmabuf.</summary>
    private const uint DmabufExtensionCount = 2;

    /// <summary>The most device extensions the context enables: two for dmabufs, two for their image layouts, one for the swapchain and one for handing images to another driver.</summary>
    private const int MaxDeviceExtensions = 6;

    /// <summary>The score of a discrete GPU.</summary>
    private const int DiscreteScore = 3;

    /// <summary>The score of an integrated GPU.</summary>
    private const int IntegratedScore = 2;

    /// <summary>The score of any other GPU, such as a software renderer.</summary>
    private const int OtherScore = 1;

    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>The bits of a Vulkan version that hold the patch number, which two versions of the same release may differ in.</summary>
    private const uint PatchMask = 0xFFF;

    /// <summary>
    /// An instance that is never destroyed, made with the first. The loader unloads the drivers when the last instance goes and loads
    /// them again for the next, and a driver that takes a thread key as it loads and never gives it back, as Mesa's gfxstream driver
    /// does, then runs the process out of the keys its libraries need, OpenSSL among them.
    /// </summary>
    private static readonly Lazy<nint> DriverHold = new(static () => CreateInstanceWith(VkConstants.ApiVersion10, ReadOnlySpan<nint>.Empty));

    /// <summary>The instance, destroyed once the context and the device no longer use it.</summary>
    private readonly VulkanInstanceHandle _instance;

    /// <summary>The device, destroyed once the context is disposed.</summary>
    private readonly VulkanDeviceHandle _device;

    /// <summary>The GPU's VkPhysicalDeviceMemoryProperties, read once because the memory types of a GPU never change.</summary>
    private readonly byte[] _memoryProperties = new byte[VkEnums.MemoryPropertiesSize];

    /// <summary>One once the context is disposed.</summary>
    private int _disposed;

    /// <summary>One once the driver reported that the device is lost.</summary>
    private int _lost;

    /// <summary>Initializes a new instance of the <see cref="VulkanContext"/> class.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="device">The device.</param>
    /// <param name="request">What the context is made for.</param>
    private VulkanContext(VulkanInstanceHandle instance, in GpuSelection selection, VulkanDeviceHandle device, ContextRequest request)
    {
        _instance = instance;
        _device = device;
        PhysicalDevice = selection.PhysicalDevice;
        SurfaceKind = request.Surface;
        CanPresent = Presents(selection, request);
        UsesDrmFormatModifier = selection.UsesDrmFormatModifier;
        Calls = new(new(device.Value), CanPresent);
        Queue = NativeMethods.GetDeviceQueue(device.Value, selection.QueueFamily, 0);
        DeviceName = selection.Name;
        QueueFamily = selection.QueueFamily;
        HasForeignQueue = selection.HasForeignQueue;
        ApiVersion = UsableVersion(request.InstanceVersion, ReadApiVersion(selection.PhysicalDevice));
        NativeMethods.GetPhysicalDeviceMemoryProperties(PhysicalDevice, _memoryProperties);

        // Set last: the trial export uses the handles above.
        CanExportDmabuf = VulkanDmabufChain.SharesWhenOffered(this, selection.CanExportDmabuf);
    }

    /// <summary>Gets the name of the GPU.</summary>
    public string DeviceName { get; }

    /// <summary>Gets a value indicating whether the GPU can export an image as a dmabuf, which is how frames reach a Wayland compositor.</summary>
    public bool CanExportDmabuf { get; }

    /// <summary>Gets a value indicating whether the device and instance have been destroyed.</summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets a value indicating whether the driver reported that the device is lost, so every later call on it fails and the owner has to make a new context.</summary>
    public bool IsLost => Volatile.Read(ref _lost) != 0;

    /// <summary>Gets a value indicating whether the context can present frames to a window through a swapchain.</summary>
    public bool CanPresent { get; }

    /// <summary>Gets the window system the context makes surfaces for, or <see cref="VulkanSurfaceKind.None"/> when its instance makes none.</summary>
    public VulkanSurfaceKind SurfaceKind { get; }

    /// <summary>Gets the graphics queue family index.</summary>
    public uint QueueFamily { get; }

    /// <summary>Gets the Vulkan version in use: the lower of the instance's and the GPU's.</summary>
    public uint ApiVersion { get; }

    /// <summary>Gets a value indicating whether the GPU can hand an image to another driver, which a dmabuf export does before the compositor reads it.</summary>
    public bool HasForeignQueue { get; }

    /// <summary>Gets the GPU's VkPhysicalDeviceMemoryProperties, 520 bytes.</summary>
    public ReadOnlySpan<byte> MemoryProperties => _memoryProperties;

    /// <summary>Gets the typed device commands a frame calls, for this context's device.</summary>
    public VulkanDeviceCalls Calls { get; }

    /// <summary>Gets the logical device, as a handle outside code can pass on but not make.</summary>
    public VkDevice LogicalDevice => new(Device);

    /// <summary>Gets the graphics queue, as a handle outside code can pass on but not make.</summary>
    public VkQueue GraphicsQueue => new(Queue);

    /// <summary>Gets a value indicating whether shared images name their layout with a DRM format modifier. Internal: only the dmabuf chain needs it.</summary>
    internal bool UsesDrmFormatModifier { get; }

    /// <summary>Gets the instance handle. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint Instance => _instance.Value;

    /// <summary>Gets the device handle. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint Device => _device.Value;

    /// <summary>Gets the physical device handle. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint PhysicalDevice { get; }

    /// <summary>Gets the graphics queue handle. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint Queue { get; }

    /// <summary>Gets the name of the device extension that shares memory as file descriptors.</summary>
    private static ReadOnlySpan<byte> ExternalMemoryFd => "VK_KHR_external_memory_fd\0"u8;

    /// <summary>Gets the name of the device extension that lets those descriptors be dmabufs.</summary>
    private static ReadOnlySpan<byte> ExternalMemoryDmaBuf => "VK_EXT_external_memory_dma_buf\0"u8;

    /// <summary>Gets the name of the device extension that presents images to a window.</summary>
    private static ReadOnlySpan<byte> SwapchainExtension => "VK_KHR_swapchain\0"u8;

    /// <summary>Gets the name of the device extension that lets an image go to another driver's queue.</summary>
    private static ReadOnlySpan<byte> QueueFamilyForeign => "VK_EXT_queue_family_foreign\0"u8;

    /// <summary>Gets the name of the device extension that lays an image out as a DRM format modifier says.</summary>
    private static ReadOnlySpan<byte> DrmFormatModifierExtension => "VK_EXT_image_drm_format_modifier\0"u8;

    /// <summary>Gets the name of the device extension the DRM format modifier one builds on.</summary>
    private static ReadOnlySpan<byte> ImageFormatListExtension => "VK_KHR_image_format_list\0"u8;

    /// <summary>Gets the name of the instance extension that every window surface builds on.</summary>
    private static ReadOnlySpan<byte> SurfaceExtension => "VK_KHR_surface\0"u8;

    /// <summary>Gets the name of the instance extension that makes a surface from an X11 window.</summary>
    private static ReadOnlySpan<byte> XlibSurfaceExtension => "VK_KHR_xlib_surface\0"u8;

    /// <summary>Gets the name of the instance extension that makes a surface from a Windows window.</summary>
    private static ReadOnlySpan<byte> Win32SurfaceExtension => "VK_KHR_win32_surface\0"u8;

    /// <summary>Creates a context on the best GPU.</summary>
    /// <returns>The context, or <see langword="null"/> when the machine has no Vulkan loader, driver or graphics queue.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VulkanContext? TryCreate() => TryCreate(VulkanSurfaceKind.None);

    /// <summary>Creates a context on the best GPU.</summary>
    /// <param name="surface">The window system to present to. When the driver has no surfaces for it, the context is still made and <see cref="CanPresent"/> is <see langword="false"/>.</param>
    /// <returns>The context, or <see langword="null"/> when the machine has no Vulkan loader, driver or graphics queue, or the process is not a 64 bit process.</returns>
    public static VulkanContext? TryCreate(VulkanSurfaceKind surface)
    {
        try
        {
            return Create(surface);
        }
        catch (Exception ex) when (IsReasonToUseTheCpu(ex))
        {
            return null;
        }
    }

    /// <summary>Tells whether a failure to make a context means the machine has no Vulkan to use, so the platform layer should draw with the CPU.</summary>
    /// <param name="error">The failure.</param>
    /// <returns><see langword="true"/> when there is no loader, driver or GPU, which is expected and not a fault.</returns>
    public static bool IsReasonToUseTheCpu(Exception error) =>
        error is DllNotFoundException or EntryPointNotFoundException or PlatformNotSupportedException;

    /// <summary>Makes something from an instance, and destroys the instance when the GPU turns out to be unusable.</summary>
    /// <typeparam name="T">The type made.</typeparam>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="instance">The instance, which has no other owner yet.</param>
    /// <param name="state">The state the maker takes.</param>
    /// <param name="make">Makes the value from the instance.</param>
    /// <returns>The value made.</returns>
    /// <exception cref="PlatformNotSupportedException">The GPU is unusable.</exception>
    public static T DestroyInstanceOnFailure<T, TState>(VulkanInstanceHandle instance, TState state, Func<VulkanInstanceHandle, TState, T> make)
    {
        try
        {
            return make(instance, state);
        }
        catch (PlatformNotSupportedException)
        {
            instance.Dispose();
            throw;
        }
    }

    /// <summary>Picks the GPU: discrete first, then integrated, then anything that has a graphics queue.</summary>
    /// <param name="candidates">Each GPU's description, or <see langword="null"/> for a GPU with no graphics queue.</param>
    /// <returns>The chosen GPU. Of GPUs with the same score, the first wins.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU has a graphics queue.</exception>
    public static GpuSelection Best(ReadOnlySpan<GpuSelection?> candidates)
    {
        GpuSelection? best = null;
        foreach (var candidate in candidates)
        {
            if (candidate is { } found && found.Score > (best?.Score ?? 0))
            {
                best = found;
            }
        }

        return best ?? throw new PlatformNotSupportedException("No GPU has a graphics queue.");
    }

    /// <summary>Describes a GPU from what the driver reported about it.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <param name="families">The GPU's VkQueueFamilyProperties.</param>
    /// <param name="properties">The GPU's VkPhysicalDeviceProperties.</param>
    /// <param name="extensions">The GPU's VkExtensionProperties.</param>
    /// <returns>The description, or <see langword="null"/> when the GPU has no graphics queue.</returns>
    public static GpuSelection? Describe(nint physicalDevice, uint instanceVersion, ReadOnlySpan<byte> families, ReadOnlySpan<byte> properties, ReadOnlySpan<byte> extensions)
    {
        var family = FindGraphicsFamily(families);
        if (family < 0)
        {
            return null;
        }

        var score = MemoryMarshal.Read<uint>(properties[VkConstants.DeviceTypeOffset..]) switch
        {
            VkConstants.DiscreteGpu => DiscreteScore,
            VkConstants.IntegratedGpu => IntegratedScore,
            _ => OtherScore,
        };
        var found = ReadExtensions(extensions);
        var name = Encoding.UTF8.GetString(UpToNull(properties.Slice(VkConstants.DeviceNameOffset, VkConstants.DeviceNameLength)));
        var version = UsableVersion(instanceVersion, MemoryMarshal.Read<uint>(properties[VkConstants.ApiVersionOffset..]));

        // External memory is part of Vulkan 1.1. On 1.0 it is an extension whose own requirements are instance extensions, which are
        // not enabled, so a dmabuf export needs 1.1 on both the instance and the GPU.
        return new(physicalDevice, name, (uint)family, score, found.Dmabuf && version >= VkConstants.ApiVersion11, found.Swapchain, found.ForeignQueue)
        {
            HasDrmFormatModifier = found.DrmFormatModifier,
        };
    }

    /// <summary>Gives the Vulkan version a device works at: the lower of the instance's and the GPU's, ignoring the patch number.</summary>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <param name="deviceVersion">The highest Vulkan version the GPU supports.</param>
    /// <returns>The lower version, with its patch number cleared.</returns>
    public static uint UsableVersion(uint instanceVersion, uint deviceVersion) => Math.Min(instanceVersion, deviceVersion) & ~PatchMask;

    /// <summary>Finds the first queue family that can draw.</summary>
    /// <param name="families">The GPU's VkQueueFamilyProperties.</param>
    /// <returns>The family index, or -1 when there is none.</returns>
    public static int FindGraphicsFamily(ReadOnlySpan<byte> families)
    {
        for (var i = 0; (i + 1) * VkConstants.QueueFamilyPropertiesSize <= families.Length; i++)
        {
            if ((MemoryMarshal.Read<uint>(families[(i * VkConstants.QueueFamilyPropertiesSize)..]) & VkConstants.QueueGraphicsBit) != 0)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Finds the optional extensions a GPU has: those that export memory as a dmabuf and lay it out, the swapchain and the foreign queue.</summary>
    /// <param name="extensions">The GPU's VkExtensionProperties.</param>
    /// <returns>What the GPU has.</returns>
    public static GpuExtensions ReadExtensions(ReadOnlySpan<byte> extensions)
    {
        var fd = false;
        var dmabuf = false;
        var swapchain = false;
        var foreign = false;
        var modifier = false;
        var formatList = false;
        for (var at = 0; at + VkConstants.ExtensionPropertiesSize <= extensions.Length; at += VkConstants.ExtensionPropertiesSize)
        {
            var name = UpToNull(extensions.Slice(at, VkConstants.ExtensionNameLength));
            fd |= name.SequenceEqual(ExternalMemoryFd[..^1]);
            dmabuf |= name.SequenceEqual(ExternalMemoryDmaBuf[..^1]);
            swapchain |= name.SequenceEqual(SwapchainExtension[..^1]);
            foreign |= name.SequenceEqual(QueueFamilyForeign[..^1]);
            modifier |= name.SequenceEqual(DrmFormatModifierExtension[..^1]);
            formatList |= name.SequenceEqual(ImageFormatListExtension[..^1]);
        }

        return new(fd && dmabuf, swapchain, foreign) { DrmFormatModifier = modifier && formatList };
    }

    /// <summary>Lists the device extensions to turn on.</summary>
    /// <param name="extensions">The extensions the GPU has.</param>
    /// <param name="names">Receives the addresses of the extension names. It holds at least four.</param>
    /// <param name="fd">The address of the name of the extension that shares memory as file descriptors.</param>
    /// <param name="dmabuf">The address of the name of the extension that lets those descriptors be dmabufs.</param>
    /// <param name="swapchain">The address of the name of the swapchain extension.</param>
    /// <param name="foreign">The address of the name of the extension that lets an image go to another driver's queue.</param>
    /// <returns>The number of names written.</returns>
    public static uint DeviceExtensionNames(GpuExtensions extensions, Span<nint> names, nint fd, nint dmabuf, nint swapchain, nint foreign)
    {
        var count = 0;
        if (extensions.Dmabuf)
        {
            names[0] = fd;
            names[1] = dmabuf;
            count = (int)DmabufExtensionCount;
        }

        if (extensions.Swapchain)
        {
            names[count] = swapchain;
            count++;
        }

        if (extensions.ForeignQueue && extensions.Dmabuf)
        {
            names[count] = foreign;
            count++;
        }

        return (uint)count;
    }

    /// <summary>Adds the names of the extensions that lay a shared image out as a DRM format modifier says, when the GPU is to use them.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="names">The extension names written so far, with room for two more.</param>
    /// <param name="count">The number of names written so far.</param>
    /// <param name="imageFormatList">The address of the name of the extension that lists the formats an image may be viewed as.</param>
    /// <param name="drmFormatModifier">The address of the name of the DRM format modifier extension.</param>
    /// <returns>The number of names written.</returns>
    public static uint DrmModifierExtensionNames(in GpuSelection selection, Span<nint> names, uint count, nint imageFormatList, nint drmFormatModifier)
    {
        if (!selection.UsesDrmFormatModifier)
        {
            return count;
        }

        names[(int)count] = imageFormatList;
        names[(int)count + 1] = drmFormatModifier;
        return count + 1 + 1;
    }

    /// <summary>Gives the name of the instance extension that makes a surface from a window system's window.</summary>
    /// <param name="surface">The window system.</param>
    /// <returns>The null-terminated extension name, or nothing for <see cref="VulkanSurfaceKind.None"/>.</returns>
    public static ReadOnlySpan<byte> WindowSurfaceExtension(VulkanSurfaceKind surface) => surface switch
    {
        VulkanSurfaceKind.Xlib => XlibSurfaceExtension,
        VulkanSurfaceKind.Win32 => Win32SurfaceExtension,
        _ => default,
    };

    /// <summary>Cuts a fixed size text field at its terminating null.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The text before the null, or the whole field when it has none.</returns>
    public static ReadOnlySpan<byte> UpToNull(ReadOnlySpan<byte> field)
    {
        var length = field.IndexOf((byte)0);
        return length < 0 ? field : field[..length];
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // A second call would destroy a device and instance that no longer exist, which the driver treats as a fatal error.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // The device handle waits for the GPU to go idle and keeps the instance alive until it has destroyed the device.
        _device.Dispose();
        _instance.Dispose();
    }

    /// <summary>Takes the VkResult of a call on the device and records whether it says the device is lost.</summary>
    /// <param name="result">The VkResult.</param>
    /// <returns><see langword="true"/> when the device is lost, now or earlier; every call on it fails from then on.</returns>
    public bool NoteResult(int result)
    {
        if (VkResults.IsDeviceLost(result))
        {
            Volatile.Write(ref _lost, 1);
        }

        return IsLost;
    }

    /// <summary>Creates the instance and device.</summary>
    /// <param name="surface">The window system to present to.</param>
    /// <returns>The context.</returns>
    /// <exception cref="PlatformNotSupportedException">The machine has no usable GPU, or the process is not a 64 bit process.</exception>
    private static VulkanContext Create(VulkanSurfaceKind surface)
    {
        SixtyFourBitProcess.Require();
        var window = surface == VulkanSurfaceKind.None ? null : CreateWindowInstance(surface);
        var instance = window ?? CreateInstance();
        var request = new ContextRequest(instance.ApiVersion, window is null ? VulkanSurfaceKind.None : surface);
        return DestroyInstanceOnFailure(instance.Owner, request, Build);
    }

    /// <summary>Picks the GPU, makes the device and builds the context around them.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="request">What the context is made for.</param>
    /// <returns>The context.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU is usable.</exception>
    private static VulkanContext Build(VulkanInstanceHandle instance, ContextRequest request)
    {
        var selection = SelectGpu(instance.Value, request.InstanceVersion);
        var device = new VulkanDeviceHandle(CreateDevice(selection, Presents(selection, request)), instance);
        return new(instance, selection, device, request);
    }

    /// <summary>Tells whether a context can present: the swapchain extension needs the surface extensions, which only a window instance has.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="request">What the context is made for.</param>
    /// <returns><see langword="true"/> when the device gets the swapchain extension.</returns>
    private static bool Presents(in GpuSelection selection, ContextRequest request) =>
        request.Surface != VulkanSurfaceKind.None && selection.HasSwapchain;

    /// <summary>Creates an instance, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <returns>The instance and its version.</returns>
    /// <exception cref="PlatformNotSupportedException">No driver accepted an instance.</exception>
    private static VulkanInstance CreateInstance() =>
        TryCreateInstance(ReadOnlySpan<nint>.Empty) ?? throw new PlatformNotSupportedException("No Vulkan driver accepted an instance.");

    /// <summary>Creates an instance that can make window surfaces, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <param name="surface">The window system.</param>
    /// <returns>The instance and its version, or <see langword="null"/> when the driver has no window surfaces.</returns>
    private static VulkanInstance? CreateWindowInstance(VulkanSurfaceKind surface)
    {
        // The names are literals in the assembly's image, so their addresses never change.
        ReadOnlySpan<nint> names = [VkWriter.AddressOf(SurfaceExtension), VkWriter.AddressOf(WindowSurfaceExtension(surface))];
        return TryCreateInstance(names);
    }

    /// <summary>Creates an instance with some extensions, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <param name="extensionNames">The addresses of the instance extension names.</param>
    /// <returns>The instance and its version, or <see langword="null"/> when the driver refused both.</returns>
    private static VulkanInstance? TryCreateInstance(ReadOnlySpan<nint> extensionNames)
    {
        foreach (var version in (ReadOnlySpan<uint>)[VkConstants.ApiVersion11, VkConstants.ApiVersion10])
        {
            var instance = CreateInstanceWith(version, extensionNames);
            if (instance == 0)
            {
                continue;
            }

            _ = DriverHold.Value;
            return new(new(instance), version);
        }

        return null;
    }

    /// <summary>Creates an instance for one API version.</summary>
    /// <param name="version">The API version.</param>
    /// <param name="extensionNames">The addresses of the instance extension names.</param>
    /// <returns>The instance handle, or 0 when the driver refused.</returns>
    private static nint CreateInstanceWith(uint version, ReadOnlySpan<nint> extensionNames)
    {
        Span<byte> application = stackalloc byte[StructSize];
        var applicationWriter = new VkWriter(application);
        applicationWriter.U32(VkConstants.ApplicationInfoType);
        applicationWriter.Pointer(0);
        applicationWriter.Pointer(0);
        applicationWriter.U32(0);
        applicationWriter.Pointer(0);
        applicationWriter.U32(0);
        applicationWriter.U32(version);
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkConstants.InstanceCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.Pointer(VkWriter.AddressOf(application));
        writer.U32(0);
        writer.Pointer(0);
        writer.U32((uint)extensionNames.Length);
        writer.Pointer(VkWriter.AddressOf(extensionNames));
        return VkResults.MadeOrNone(NativeMethods.CreateInstance(info, out var instance), instance);
    }

    /// <summary>Reads every GPU the instance sees and picks the best.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <returns>The chosen GPU.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU has a graphics queue.</exception>
    private static GpuSelection SelectGpu(nint instance, uint instanceVersion)
    {
        var count = (uint)MaxDevices;
        Span<nint> devices = stackalloc nint[MaxDevices];
        _ = NativeMethods.EnumeratePhysicalDevices(instance, ref count, devices);
        var candidates = new GpuSelection?[count];
        for (var i = 0; i < candidates.Length; i++)
        {
            candidates[i] = Inspect(devices[i], instanceVersion);
        }

        return Best(candidates);
    }

    /// <summary>Reads the highest Vulkan version a GPU supports.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <returns>The version.</returns>
    private static uint ReadApiVersion(nint physicalDevice)
    {
        Span<byte> properties = stackalloc byte[VkConstants.PhysicalDevicePropertiesSize];
        NativeMethods.GetPhysicalDeviceProperties(physicalDevice, properties);
        return MemoryMarshal.Read<uint>(properties[VkConstants.ApiVersionOffset..]);
    }

    /// <summary>Reads what a GPU offers.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <returns>The description, or <see langword="null"/> when the GPU has no graphics queue.</returns>
    private static GpuSelection? Inspect(nint physicalDevice, uint instanceVersion)
    {
        var familyCount = (uint)MaxQueueFamilies;
        Span<byte> families = stackalloc byte[MaxQueueFamilies * VkConstants.QueueFamilyPropertiesSize];
        NativeMethods.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref familyCount, families);
        Span<byte> properties = stackalloc byte[VkConstants.PhysicalDevicePropertiesSize];
        NativeMethods.GetPhysicalDeviceProperties(physicalDevice, properties);
        var extensionCount = (uint)MaxExtensions;
        Span<byte> extensions = stackalloc byte[MaxExtensions * VkConstants.ExtensionPropertiesSize];
        _ = NativeMethods.EnumerateDeviceExtensionProperties(physicalDevice, ref extensionCount, extensions);
        return Describe(
            physicalDevice,
            instanceVersion,
            families[..((int)familyCount * VkConstants.QueueFamilyPropertiesSize)],
            properties,
            extensions[..((int)extensionCount * VkConstants.ExtensionPropertiesSize)]);
    }

    /// <summary>Creates the logical device with one graphics queue, and the dmabuf export, swapchain and foreign queue extensions when the GPU has them.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="presents">Whether to turn the swapchain extension on.</param>
    /// <returns>The device handle.</returns>
    /// <exception cref="PlatformNotSupportedException">The GPU refused to create a device.</exception>
    private static nint CreateDevice(in GpuSelection selection, bool presents)
    {
        var priority = QueuePriority;
        Span<byte> queue = stackalloc byte[StructSize];
        var queueWriter = new VkWriter(queue);
        queueWriter.U32(VkConstants.DeviceQueueCreateInfoType);
        queueWriter.Pointer(0);
        queueWriter.U32(0);
        queueWriter.U32(selection.QueueFamily);
        queueWriter.U32(1);
        queueWriter.Pointer(VkWriter.AddressOf(new ReadOnlySpan<float>(in priority)));
        Span<nint> names = stackalloc nint[MaxDeviceExtensions];
        var extensions = new GpuExtensions(selection.CanExportDmabuf, presents, selection.HasForeignQueue);
        var count = DeviceExtensionNames(
            extensions,
            names,
            VkWriter.AddressOf(ExternalMemoryFd),
            VkWriter.AddressOf(ExternalMemoryDmaBuf),
            VkWriter.AddressOf(SwapchainExtension),
            VkWriter.AddressOf(QueueFamilyForeign));
        count = DrmModifierExtensionNames(selection, names, count, VkWriter.AddressOf(ImageFormatListExtension), VkWriter.AddressOf(DrmFormatModifierExtension));

        // Vulkan ignores the name list when the count is zero, so the list can always be passed.
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkConstants.DeviceCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(queue));
        writer.U32(0);
        writer.Pointer(0);
        writer.U32(count);
        writer.Pointer(VkWriter.AddressOf(names));
        writer.Pointer(0);
        return VkResults.MadeOrUnsupported(NativeMethods.CreateDevice(selection.PhysicalDevice, info, out var device), device, "The GPU refused to create a Vulkan device.");
    }

    /// <summary>An instance and the Vulkan version it was made for.</summary>
    /// <param name="Owner">The handle that owns the instance.</param>
    /// <param name="ApiVersion">The Vulkan version.</param>
    private readonly record struct VulkanInstance(VulkanInstanceHandle Owner, uint ApiVersion);

    /// <summary>What a context is made for.</summary>
    /// <param name="InstanceVersion">The Vulkan version the instance was made for.</param>
    /// <param name="Surface">The window system whose surface extensions the instance has.</param>
    private readonly record struct ContextRequest(uint InstanceVersion, VulkanSurfaceKind Surface);
}
