// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Core.Platform;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A Vulkan instance, the best GPU on the machine, a logical device and its graphics queue.</summary>
[DebuggerDisplay("VulkanContext: {DeviceName}")]
public sealed unsafe class VulkanContext : IDisposable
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

    /// <summary>The number of instance extensions needed to present to an X11 window.</summary>
    private const uint SurfaceExtensionCount = 2;

    /// <summary>The most device extensions the context enables: two for dmabufs and one for the swapchain.</summary>
    private const int MaxDeviceExtensions = 3;

    /// <summary>The score of a discrete GPU.</summary>
    private const int DiscreteScore = 3;

    /// <summary>The score of an integrated GPU.</summary>
    private const int IntegratedScore = 2;

    /// <summary>The score of any other GPU, such as a software renderer.</summary>
    private const int OtherScore = 1;

    /// <summary>The names the Vulkan loader goes by on Windows, Linux and macOS.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> LoaderNames = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [NativeMethods.Library] = ["vulkan-1.dll", "libvulkan.so.1", "libvulkan.so", "libvulkan.1.dylib", "libMoltenVK.dylib"],
    };

    /// <summary>The instance handle.</summary>
    private readonly ulong _instance;

    /// <summary>The device handle.</summary>
    private readonly ulong _device;

    /// <summary>One once the context is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="VulkanContext"/> class.</summary>
    /// <param name="instance">The instance handle.</param>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="device">The device handle.</param>
    private VulkanContext(ulong instance, in GpuSelection selection, ulong device)
    {
        _instance = instance;
        _device = device;
        PhysicalDevice = selection.PhysicalDevice;
        ulong queue;
        NativeMethods.GetDeviceQueue(device, selection.QueueFamily, 0, &queue);
        Queue = queue;
        DeviceName = selection.Name;
        QueueFamily = selection.QueueFamily;

        // Set last: the trial export uses the handles above.
        CanExportDmabuf = selection.CanExportDmabuf && VulkanDmabufChain.Shares(this);
    }

    /// <summary>Gets the name of the GPU.</summary>
    public string DeviceName { get; }

    /// <summary>Gets the graphics queue family index.</summary>
    public uint QueueFamily { get; }

    /// <summary>Gets a value indicating whether the GPU can export an image as a dmabuf, which is how frames reach a Wayland compositor.</summary>
    public bool CanExportDmabuf { get; }

    /// <summary>Gets a value indicating whether the context can present frames to a window through a swapchain.</summary>
    public bool CanPresent { get; private init; }

    /// <summary>Gets the instance handle.</summary>
    internal ulong Instance => _instance;

    /// <summary>Gets the device handle.</summary>
    internal ulong Device => _device;

    /// <summary>Gets the physical device handle.</summary>
    internal ulong PhysicalDevice { get; }

    /// <summary>Gets the graphics queue handle.</summary>
    internal ulong Queue { get; }

    /// <summary>Gets the name of the device extension that shares memory as file descriptors.</summary>
    private static ReadOnlySpan<byte> ExternalMemoryFd => "VK_KHR_external_memory_fd\0"u8;

    /// <summary>Gets the name of the device extension that lets those descriptors be dmabufs.</summary>
    private static ReadOnlySpan<byte> ExternalMemoryDmaBuf => "VK_EXT_external_memory_dma_buf\0"u8;

    /// <summary>Gets the name of the device extension that presents images to a window.</summary>
    private static ReadOnlySpan<byte> SwapchainExtension => "VK_KHR_swapchain\0"u8;

    /// <summary>Gets the name of the instance extension that every window surface builds on.</summary>
    private static ReadOnlySpan<byte> SurfaceExtension => "VK_KHR_surface\0"u8;

    /// <summary>Gets the name of the instance extension that makes a surface from an X11 window.</summary>
    private static ReadOnlySpan<byte> XlibSurfaceExtension => "VK_KHR_xlib_surface\0"u8;

    /// <summary>Gets the name of the instance extension that makes a surface from a Windows window.</summary>
    private static ReadOnlySpan<byte> Win32SurfaceExtension => "VK_KHR_win32_surface\0"u8;

    /// <summary>Creates a context on the best GPU.</summary>
    /// <returns>The context, or <see langword="null"/> when the machine has no Vulkan loader, driver or graphics queue.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VulkanContext? TryCreate() => TryCreate(forWindow: false);

    /// <summary>Creates a context on the best GPU.</summary>
    /// <param name="forWindow">Whether to ask for window presentation. When the driver has none, the context is still made and <see cref="CanPresent"/> is <see langword="false"/>.</param>
    /// <returns>The context, or <see langword="null"/> when the machine has no Vulkan loader, driver or graphics queue.</returns>
    public static VulkanContext? TryCreate(bool forWindow)
    {
        _ = NativeLibraries.Register(typeof(NativeMethods).Assembly, LoaderNames);
        try
        {
            return Create(forWindow);
        }
        catch (Exception ex) when (IsReasonToUseTheCpu(ex))
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // A second call would destroy a device and instance that no longer exist, which the driver treats as a fatal error.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _ = NativeMethods.DeviceWaitIdle(_device);
        NativeMethods.DestroyDevice(_device, null);
        NativeMethods.DestroyInstance(_instance, null);
    }

    /// <summary>Tells whether a failure to make a context means the machine has no Vulkan to use, so the platform layer should draw with the CPU.</summary>
    /// <param name="error">The failure.</param>
    /// <returns><see langword="true"/> when there is no loader, driver or GPU, which is expected and not a fault.</returns>
    internal static bool IsReasonToUseTheCpu(Exception error) =>
        error is DllNotFoundException or EntryPointNotFoundException or PlatformNotSupportedException;

    /// <summary>Makes something from an instance, and destroys the instance when the GPU turns out to be unusable.</summary>
    /// <typeparam name="T">The type made.</typeparam>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="instance">The instance, which has no other owner yet.</param>
    /// <param name="state">The state the maker takes.</param>
    /// <param name="make">Makes the value from the instance.</param>
    /// <returns>The value made.</returns>
    /// <exception cref="PlatformNotSupportedException">The GPU is unusable.</exception>
    internal static T DestroyInstanceOnFailure<T, TState>(ulong instance, TState state, Func<ulong, TState, T> make)
    {
        try
        {
            return make(instance, state);
        }
        catch (PlatformNotSupportedException)
        {
            NativeMethods.DestroyInstance(instance, null);
            throw;
        }
    }

    /// <summary>Picks the GPU: discrete first, then integrated, then anything that has a graphics queue.</summary>
    /// <param name="candidates">Each GPU's description, or <see langword="null"/> for a GPU with no graphics queue.</param>
    /// <returns>The chosen GPU. Of GPUs with the same score, the first wins.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU has a graphics queue.</exception>
    internal static GpuSelection Best(ReadOnlySpan<GpuSelection?> candidates)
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
    /// <param name="families">The GPU's VkQueueFamilyProperties.</param>
    /// <param name="properties">The GPU's VkPhysicalDeviceProperties.</param>
    /// <param name="extensions">The GPU's VkExtensionProperties.</param>
    /// <returns>The description, or <see langword="null"/> when the GPU has no graphics queue.</returns>
    internal static GpuSelection? Describe(ulong physicalDevice, ReadOnlySpan<byte> families, ReadOnlySpan<byte> properties, ReadOnlySpan<byte> extensions)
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
        return new(physicalDevice, name, (uint)family, score, found.Dmabuf, found.Swapchain);
    }

    /// <summary>Finds the first queue family that can draw.</summary>
    /// <param name="families">The GPU's VkQueueFamilyProperties.</param>
    /// <returns>The family index, or -1 when there is none.</returns>
    internal static int FindGraphicsFamily(ReadOnlySpan<byte> families)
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

    /// <summary>Finds the optional extensions a GPU has: the two that export memory as a dmabuf and the swapchain.</summary>
    /// <param name="extensions">The GPU's VkExtensionProperties.</param>
    /// <returns>What the GPU has.</returns>
    internal static GpuExtensions ReadExtensions(ReadOnlySpan<byte> extensions)
    {
        var fd = false;
        var dmabuf = false;
        var swapchain = false;
        for (var at = 0; at + VkConstants.ExtensionPropertiesSize <= extensions.Length; at += VkConstants.ExtensionPropertiesSize)
        {
            var name = UpToNull(extensions.Slice(at, VkConstants.ExtensionNameLength));
            fd |= name.SequenceEqual(ExternalMemoryFd[..^1]);
            dmabuf |= name.SequenceEqual(ExternalMemoryDmaBuf[..^1]);
            swapchain |= name.SequenceEqual(SwapchainExtension[..^1]);
        }

        return new(fd && dmabuf, swapchain);
    }

    /// <summary>Lists the device extensions to turn on.</summary>
    /// <param name="extensions">The extensions the GPU has.</param>
    /// <param name="names">Receives the addresses of the extension names. It holds at least three.</param>
    /// <param name="fd">The address of the name of the extension that shares memory as file descriptors.</param>
    /// <param name="dmabuf">The address of the name of the extension that lets those descriptors be dmabufs.</param>
    /// <param name="swapchain">The address of the name of the swapchain extension.</param>
    /// <returns>The number of names written.</returns>
    internal static uint DeviceExtensionNames(GpuExtensions extensions, Span<ulong> names, ulong fd, ulong dmabuf, ulong swapchain)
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

        return (uint)count;
    }

    /// <summary>Gives the name of the instance extension that makes a surface from a window on this system.</summary>
    /// <param name="windows">Whether the system is Windows. Every other system the backend runs on has X11 windows.</param>
    /// <returns>The null-terminated extension name.</returns>
    internal static ReadOnlySpan<byte> WindowSurfaceExtension(bool windows) => windows ? Win32SurfaceExtension : XlibSurfaceExtension;

    /// <summary>Cuts a fixed size text field at its terminating null.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The text before the null, or the whole field when it has none.</returns>
    internal static ReadOnlySpan<byte> UpToNull(ReadOnlySpan<byte> field)
    {
        var length = field.IndexOf((byte)0);
        return length < 0 ? field : field[..length];
    }

    /// <summary>Creates the instance and device.</summary>
    /// <param name="forWindow">Whether to ask for X11 window presentation.</param>
    /// <returns>The context.</returns>
    /// <exception cref="PlatformNotSupportedException">The machine has no usable GPU.</exception>
    private static VulkanContext Create(bool forWindow)
    {
        var windowInstance = forWindow ? CreateWindowInstance() : 0;
        var instance = windowInstance != 0 ? windowInstance : CreateInstance();
        return DestroyInstanceOnFailure(instance, windowInstance != 0, static (made, canPresent) =>
        {
            var selection = SelectGpu(made);
            return new VulkanContext(made, selection, CreateDevice(selection)) { CanPresent = canPresent && selection.HasSwapchain };
        });
    }

    /// <summary>Creates an instance, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <returns>The instance handle.</returns>
    /// <exception cref="PlatformNotSupportedException">No driver accepted an instance.</exception>
    private static ulong CreateInstance()
    {
        foreach (var version in (ReadOnlySpan<uint>)[VkConstants.ApiVersion11, VkConstants.ApiVersion10])
        {
            var instance = CreateInstanceWith(version, 0, 0);
            if (instance != 0)
            {
                return instance;
            }
        }

        throw new PlatformNotSupportedException("No Vulkan driver accepted an instance.");
    }

    /// <summary>Creates an instance that can make window surfaces, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <returns>The instance handle, or 0 when the driver has no window surfaces.</returns>
    private static ulong CreateWindowInstance()
    {
        fixed (byte* surface = SurfaceExtension)
        {
            fixed (byte* platform = WindowSurfaceExtension(OperatingSystem.IsWindows()))
            {
                ulong* names = stackalloc ulong[] { (ulong)surface, (ulong)platform };
                foreach (var version in (ReadOnlySpan<uint>)[VkConstants.ApiVersion11, VkConstants.ApiVersion10])
                {
                    var instance = CreateInstanceWith(version, SurfaceExtensionCount, (ulong)names);
                    if (instance != 0)
                    {
                        return instance;
                    }
                }
            }
        }

        return 0;
    }

    /// <summary>Creates an instance for one API version.</summary>
    /// <param name="version">The API version.</param>
    /// <param name="extensionCount">The number of instance extensions.</param>
    /// <param name="extensionNames">The address of the extension name pointers.</param>
    /// <returns>The instance handle, or 0 when the driver refused.</returns>
    private static ulong CreateInstanceWith(uint version, uint extensionCount, ulong extensionNames)
    {
        var application = new VkApplicationInfo { SType = VkConstants.ApplicationInfoType, ApiVersion = version };
        var info = new VkInstanceCreateInfo
        {
            SType = VkConstants.InstanceCreateInfoType,
            ApplicationInfo = (ulong)&application,
            EnabledExtensionCount = extensionCount,
            EnabledExtensionNames = extensionNames,
        };
        ulong instance;
        return VkResults.MadeOrNone(NativeMethods.CreateInstance(&info, null, &instance), instance);
    }

    /// <summary>Reads every GPU the instance sees and picks the best.</summary>
    /// <param name="instance">The instance.</param>
    /// <returns>The chosen GPU.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU has a graphics queue.</exception>
    private static GpuSelection SelectGpu(ulong instance)
    {
        uint count = MaxDevices;
        ulong* devices = stackalloc ulong[MaxDevices];
        _ = NativeMethods.EnumeratePhysicalDevices(instance, &count, devices);
        var candidates = new GpuSelection?[count];
        for (var i = 0; i < candidates.Length; i++)
        {
            candidates[i] = Inspect(devices[i]);
        }

        return Best(candidates);
    }

    /// <summary>Reads what a GPU offers.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <returns>The description, or <see langword="null"/> when the GPU has no graphics queue.</returns>
    private static GpuSelection? Inspect(ulong physicalDevice)
    {
        uint familyCount = MaxQueueFamilies;
        byte* families = stackalloc byte[MaxQueueFamilies * VkConstants.QueueFamilyPropertiesSize];
        NativeMethods.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, &familyCount, families);
        byte* properties = stackalloc byte[VkConstants.PhysicalDevicePropertiesSize];
        NativeMethods.GetPhysicalDeviceProperties(physicalDevice, properties);
        uint extensionCount = MaxExtensions;
        byte* extensions = stackalloc byte[MaxExtensions * VkConstants.ExtensionPropertiesSize];
        _ = NativeMethods.EnumerateDeviceExtensionProperties(physicalDevice, null, &extensionCount, extensions);
        return Describe(
            physicalDevice,
            new(families, (int)familyCount * VkConstants.QueueFamilyPropertiesSize),
            new(properties, VkConstants.PhysicalDevicePropertiesSize),
            new(extensions, (int)extensionCount * VkConstants.ExtensionPropertiesSize));
    }

    /// <summary>Creates the logical device with one graphics queue, and the dmabuf export and swapchain extensions when the GPU has them.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <returns>The device handle.</returns>
    /// <exception cref="PlatformNotSupportedException">The GPU refused to create a device.</exception>
    private static ulong CreateDevice(in GpuSelection selection)
    {
        var priority = QueuePriority;
        var queue = new VkDeviceQueueCreateInfo { SType = VkConstants.DeviceQueueCreateInfoType, QueueFamilyIndex = selection.QueueFamily, QueueCount = 1, QueuePriorities = (ulong)&priority };
        fixed (byte* fd = ExternalMemoryFd)
        {
            fixed (byte* dmabuf = ExternalMemoryDmaBuf)
            {
                fixed (byte* swapchain = SwapchainExtension)
                {
                    ulong* names = stackalloc ulong[MaxDeviceExtensions];
                    var extensions = new GpuExtensions(selection.CanExportDmabuf, selection.HasSwapchain);

                    // Vulkan ignores the name list when the count is zero, so the list can always be passed.
                    var info = new VkDeviceCreateInfo
                    {
                        SType = VkConstants.DeviceCreateInfoType,
                        QueueCreateInfoCount = 1,
                        QueueCreateInfos = (ulong)&queue,
                        EnabledExtensionCount = DeviceExtensionNames(extensions, new(names, MaxDeviceExtensions), (ulong)fd, (ulong)dmabuf, (ulong)swapchain),
                        EnabledExtensionNames = (ulong)names,
                    };
                    ulong device;
                    return VkResults.MadeOrUnsupported(NativeMethods.CreateDevice(selection.PhysicalDevice, &info, null, &device), device, "The GPU refused to create a Vulkan device.");
                }
            }
        }
    }
}
