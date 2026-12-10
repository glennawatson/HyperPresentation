// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>How the smooth sampler walks along one source row.</summary>
/// <param name="Start">The 16.16 source column position of the first pixel, 64 bits wide so a source of any width fits.</param>
/// <param name="Step">The 16.16 source step per destination pixel.</param>
[DebuggerDisplay("SampleWalk {Start} + {Step}")]
internal readonly record struct SampleWalk(long Start, long Step);
