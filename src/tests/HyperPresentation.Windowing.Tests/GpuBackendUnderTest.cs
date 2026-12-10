// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A GPU backend with the read-back and size each GPU backend has outside <see cref="IRenderBackend"/>.</summary>
/// <param name="Backend">The backend.</param>
/// <param name="ReadPixels">Reads its last frame back.</param>
/// <param name="Size">Gets its current size.</param>
[DebuggerDisplay("GpuBackendUnderTest: {Backend.Kind}")]
internal sealed record GpuBackendUnderTest(IRenderBackend Backend, PixelReader ReadPixels, Func<SurfaceSize> Size);
