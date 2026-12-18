// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// That every value the Metal and Cocoa layers pass to the frameworks as a number is the value the SDK's headers declare, so the
/// libraries send what Apple's headers define. The test side copies are written out from those headers.
/// </summary>
public sealed class NativeEnumValueTests
{
    /// <summary>Verifies the Metal values.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MetalValuesMatchTheHeaders()
    {
        long[] ours =
        [
            (long)MetalBlendFactor.Zero, (long)MetalBlendFactor.One, (long)MetalBlendFactor.OneMinusSourceAlpha,
            (long)MetalCommandBufferStatus.NotEnqueued, (long)MetalCommandBufferStatus.Enqueued, (long)MetalCommandBufferStatus.Committed,
            (long)MetalCommandBufferStatus.Scheduled, (long)MetalCommandBufferStatus.Completed, (long)MetalCommandBufferStatus.Error,
            (long)MetalLoadAction.DontCare, (long)MetalLoadAction.Load, (long)MetalLoadAction.Clear,
            (long)MetalPixelFormat.Invalid, (long)MetalPixelFormat.Bgra8Unorm,
            (long)MetalPrimitiveType.Point, (long)MetalPrimitiveType.Triangle,
            (long)MetalResourceOptions.StorageModeShared,
            (long)MetalSamplerFilter.Nearest, (long)MetalSamplerFilter.Linear,
            (long)MetalStorageMode.Shared, (long)MetalStorageMode.Managed, (long)MetalStorageMode.Private,
            (long)MetalStoreAction.DontCare, (long)MetalStoreAction.Store,
            (long)MetalTextureUsage.None, (long)MetalTextureUsage.ShaderRead, (long)MetalTextureUsage.RenderTarget,
        ];
        long[] bindings =
        [
            (long)MtlBlendFactor.Zero, (long)MtlBlendFactor.One, (long)MtlBlendFactor.OneMinusSourceAlpha,
            (long)MtlCommandBufferStatus.NotEnqueued, (long)MtlCommandBufferStatus.Enqueued, (long)MtlCommandBufferStatus.Committed,
            (long)MtlCommandBufferStatus.Scheduled, (long)MtlCommandBufferStatus.Completed, (long)MtlCommandBufferStatus.Error,
            (long)MtlLoadAction.DontCare, (long)MtlLoadAction.Load, (long)MtlLoadAction.Clear,
            (long)MtlPixelFormat.Invalid, (long)MtlPixelFormat.BGRA8Unorm,
            (long)MtlPrimitiveType.Point, (long)MtlPrimitiveType.Triangle,
            (long)MtlResourceOptions.StorageModeShared,
            (long)MtlSamplerMinMagFilter.Nearest, (long)MtlSamplerMinMagFilter.Linear,
            (long)MtlStorageMode.Shared, (long)MtlStorageMode.Managed, (long)MtlStorageMode.Private,
            (long)MtlStoreAction.DontCare, (long)MtlStoreAction.Store,
            (long)MtlTextureUsage.Unknown, (long)MtlTextureUsage.ShaderRead, (long)MtlTextureUsage.RenderTarget,
        ];

        await Assert.That(string.Join(',', ours)).IsEqualTo(string.Join(',', bindings));
    }

    /// <summary>Verifies the AppKit values.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CocoaValuesMatchTheHeaders()
    {
        long[] ours =
        [
            (long)CocoaAlertStyle.Warning, (long)CocoaAlertStyle.Informational, (long)CocoaAlertStyle.Critical,
            (long)CocoaEventType.LeftMouseDown, (long)CocoaEventType.LeftMouseUp, (long)CocoaEventType.RightMouseDown,
            (long)CocoaEventType.RightMouseUp, (long)CocoaEventType.MouseMoved, (long)CocoaEventType.LeftMouseDragged,
            (long)CocoaEventType.RightMouseDragged, (long)CocoaEventType.MouseEntered, (long)CocoaEventType.MouseExited,
            (long)CocoaEventType.KeyDown, (long)CocoaEventType.KeyUp, (long)CocoaEventType.ApplicationDefined,
            (long)CocoaEventType.ScrollWheel, (long)CocoaEventType.OtherMouseDown, (long)CocoaEventType.OtherMouseUp,
            (long)CocoaEventType.OtherMouseDragged,
            (long)CocoaTrackingAreaOptions.MouseEnteredAndExited, (long)CocoaTrackingAreaOptions.ActiveAlways,
            (long)CocoaTrackingAreaOptions.InVisibleRect,
            (long)CocoaWindowStyle.None, (long)CocoaWindowStyle.Titled, (long)CocoaWindowStyle.Closable,
            (long)CocoaWindowStyle.Miniaturizable, (long)CocoaWindowStyle.Resizable,
        ];
        long[] bindings =
        [
            (long)NSAlertStyle.Warning, (long)NSAlertStyle.Informational, (long)NSAlertStyle.Critical,
            (long)NSEventType.LeftMouseDown, (long)NSEventType.LeftMouseUp, (long)NSEventType.RightMouseDown,
            (long)NSEventType.RightMouseUp, (long)NSEventType.MouseMoved, (long)NSEventType.LeftMouseDragged,
            (long)NSEventType.RightMouseDragged, (long)NSEventType.MouseEntered, (long)NSEventType.MouseExited,
            (long)NSEventType.KeyDown, (long)NSEventType.KeyUp, (long)NSEventType.ApplicationDefined,
            (long)NSEventType.ScrollWheel, (long)NSEventType.OtherMouseDown, (long)NSEventType.OtherMouseUp,
            (long)NSEventType.OtherMouseDragged,
            (long)NSTrackingAreaOptions.MouseEnteredAndExited, (long)NSTrackingAreaOptions.ActiveAlways,
            (long)NSTrackingAreaOptions.InVisibleRect,
            (long)NSWindowStyle.Borderless, (long)NSWindowStyle.Titled, (long)NSWindowStyle.Closable,
            (long)NSWindowStyle.Miniaturizable, (long)NSWindowStyle.Resizable,
        ];

        await Assert.That(string.Join(',', ours)).IsEqualTo(string.Join(',', bindings));
    }
}
