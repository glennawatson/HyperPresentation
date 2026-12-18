// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Windows;

/// <summary>What a window's platform tells the controls about itself, so shared code never asks which system it runs on.</summary>
/// <param name="Conventions">The habits of the platform and, on Linux, of its desktop.</param>
/// <param name="GpuBackend">The platform's own GPU backend, which icons are baked for even when the window falls back to the CPU.</param>
[DebuggerDisplay("PlatformTraits: {GpuBackend}")]
public sealed record PlatformTraits(InputConventions Conventions, RenderBackendKind GpuBackend);
