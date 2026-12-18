// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Starts the graphics backend a Windows window draws with, in the order the user's choice asks for, so a choice the system cannot use falls to the next one.</summary>
[SupportedOSPlatform("windows")]
public static class Win32GpuBackends
{
    /// <summary>Starts the first graphics backend that works, following the preference. Direct3D 11 is the default because it runs on every Windows GPU driver.</summary>
    /// <param name="preference">The choice of the settings.</param>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when none could start or the handle names no window, so the caller uses the processor.</returns>
    public static IRenderBackend? Start(RenderBackendPreference preference, nint window) =>
        Win32WindowHandle.Exists(window) ? InOrder(preference, window, Direct3D11, Direct3D12, Vulkan) : null;

    /// <summary>Attaches Vulkan to the window, when the machine has a Vulkan driver.</summary>
    /// <param name="context">The Vulkan context, or <see langword="null"/> when the machine has no driver.</param>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when there is no driver, no such window, or the driver cannot present to a Windows window. With no backend the context is disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VulkanRenderBackend? Vulkan(VulkanContext? context, nint window) =>
        Win32WindowHandle.Exists(window) ? WhenMade(context, window, Attach) : Refused<VulkanRenderBackend>(context);

    /// <summary>Keeps something made when it is usable, and disposes it when it is not, such as a backend that cannot present to a window.</summary>
    /// <typeparam name="T">What was made.</typeparam>
    /// <param name="made">What was made, which this owns when it is not kept.</param>
    /// <param name="usable">Whether it can be used.</param>
    /// <returns>What was made, or <see langword="null"/> once it is disposed.</returns>
    public static T? KeptIf<T>(T made, bool usable)
        where T : class, IDisposable
    {
        ArgumentNullException.ThrowIfNull(made);
        if (usable)
        {
            return made;
        }

        made.Dispose();
        return null;
    }

    /// <summary>Uses something only when it was made, such as a GPU context only a machine with a driver can make.</summary>
    /// <typeparam name="TMade">What was made.</typeparam>
    /// <typeparam name="TState">What the use needs besides it.</typeparam>
    /// <typeparam name="TResult">What the use gives.</typeparam>
    /// <param name="made">What was made, or <see langword="null"/> when it could not be.</param>
    /// <param name="state">The rest of the use's arguments.</param>
    /// <param name="use">The use.</param>
    /// <returns>What the use gives, or <see langword="null"/> when nothing was made.</returns>
    public static TResult? WhenMade<TMade, TState, TResult>(TMade? made, TState state, Func<TMade, TState, TResult?> use)
        where TMade : class
        where TResult : class => made is null ? null : use(made, state);

    /// <summary>Tells whether a failure to start Direct3D 12 means only that this machine has none, so the next backend gets its turn.</summary>
    /// <param name="error">The failure.</param>
    /// <returns><see langword="true"/> for a missing device, a missing d3d12.dll or a missing entry point in it.</returns>
    /// <remarks>Windows before version 10 has no d3d12.dll, and a GPU without a Direct3D 12 driver fails to make a device.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool MeansNoDirect3D12(Exception error) => error is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException;

    /// <summary>Gets what to ask for so that a backend of a lost one's kind is tried first.</summary>
    /// <param name="lost">The kind of the lost backend.</param>
    /// <param name="asked">What the app asked for.</param>
    /// <returns>The preference.</returns>
    internal static RenderBackendPreference PreferenceFor(RenderBackendKind lost, RenderBackendPreference asked) => lost switch
    {
        RenderBackendKind.Direct3D12 => RenderBackendPreference.Direct3D12,
        RenderBackendKind.Vulkan => RenderBackendPreference.Vulkan,
        _ => asked,
    };

    /// <summary>Disposes something that was made for a window that does not exist, and answers with nothing.</summary>
    /// <typeparam name="T">The kind of answer that was asked for.</typeparam>
    /// <param name="made">What was made, or <see langword="null"/> when nothing was.</param>
    /// <returns>Always <see langword="null"/>.</returns>
    /// <remarks>Internal: its result type appears in no parameter, so every caller would have to name it, which would lock in an awkward shape.</remarks>
    internal static T? Refused<T>(IDisposable? made)
        where T : class
    {
        made?.Dispose();
        return null;
    }

    /// <summary>Starts the backends of a window that exists, in the order the preference asks for.</summary>
    /// <param name="preference">The choice of the settings.</param>
    /// <param name="window">The native window handle.</param>
    /// <param name="direct3D11">Starts Direct3D 11.</param>
    /// <param name="direct3D12">Starts Direct3D 12.</param>
    /// <param name="vulkan">Starts Vulkan.</param>
    /// <returns>The first backend that started, or <see langword="null"/>.</returns>
    internal static IRenderBackend? InOrder(
        RenderBackendPreference preference,
        nint window,
        Func<nint, IRenderBackend?> direct3D11,
        Func<nint, IRenderBackend?> direct3D12,
        Func<nint, IRenderBackend?> vulkan) => preference switch
    {
        RenderBackendPreference.Direct3D12 => direct3D12(window) ?? direct3D11(window) ?? vulkan(window),
        RenderBackendPreference.Vulkan => vulkan(window) ?? direct3D11(window) ?? direct3D12(window),
        _ => direct3D11(window) ?? direct3D12(window) ?? vulkan(window),
    };

    /// <summary>Makes a backend, giving nothing when the failure means this machine has none of its kind.</summary>
    /// <typeparam name="T">The kind of backend.</typeparam>
    /// <param name="window">The native window handle.</param>
    /// <param name="make">Makes the backend.</param>
    /// <param name="meansNone">Tells whether a failure means there is none.</param>
    /// <returns>The backend, or <see langword="null"/>.</returns>
    internal static T? OrNone<T>(nint window, Func<nint, T> make, Func<Exception, bool> meansNone)
        where T : class
    {
        try
        {
            return make(window);
        }
        catch (Exception ex) when (meansNone(ex))
        {
            // No device, such as in a session without a GPU or a driver: the next backend gets its turn.
            return null;
        }
    }

    /// <summary>Tells whether a failure to start Direct3D 11 means only that there is no device.</summary>
    /// <param name="error">The failure.</param>
    /// <returns><see langword="true"/> for a missing device.</returns>
    internal static bool MeansNoDevice(Exception error) => error is InvalidOperationException;

    /// <summary>Starts Direct3D 11.</summary>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when this machine has no Direct3D 11 device.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Direct3DRenderBackend? Direct3D11(nint window) => OrNone(window, static handle => new Direct3DRenderBackend(handle), MeansNoDevice);

    /// <summary>Starts Direct3D 12.</summary>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when this machine has no Direct3D 12 device.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Direct3D12RenderBackend? Direct3D12(nint window) => OrNone(window, static handle => new Direct3D12RenderBackend(handle), MeansNoDirect3D12);

    /// <summary>Starts Vulkan and attaches it to the window.</summary>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when the machine has no Vulkan driver that can present to a Windows window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static VulkanRenderBackend? Vulkan(nint window) => Vulkan(VulkanContext.TryCreate(VulkanSurfaceKind.Win32), window);

    /// <summary>Makes a Vulkan backend and points it at the window, disposing it when it cannot present there.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="window">The native window handle.</param>
    /// <returns>The backend, or <see langword="null"/> when the driver cannot present to a Windows window.</returns>
    /// <remarks>
    /// Excluded from coverage: it runs only with a Windows Vulkan driver, and the Windows CI runners have no GPU driver at all, so
    /// <see cref="VulkanContext.TryCreate(VulkanSurfaceKind)"/> gives no context there. It holds only the native calls: the check for a missing
    /// driver is in <see cref="Vulkan(VulkanContext?, nint)"/> and keeping or disposing the backend in <see cref="KeptIf"/>, both tested.
    /// </remarks>
    [ExcludeFromCodeCoverage(Justification = "Needs a Windows Vulkan driver, which the Windows CI runners do not have.")]
    private static VulkanRenderBackend? Attach(VulkanContext context, nint window)
    {
        var backend = new VulkanRenderBackend(context);
        return KeptIf(backend, backend.TryPresentToWin32Window(NativeMethods.GetModuleHandle(null), window));
    }
}
