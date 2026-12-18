// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Benchmarks;

/// <summary>A window of controls on the CPU backend, as a controls benchmark measures it.</summary>
/// <param name="Backend">The CPU backend.</param>
/// <param name="Shapes">The backend's cached shapes.</param>
/// <param name="Look">The look of the controls.</param>
/// <param name="Form">The window's tree.</param>
/// <param name="Host">The window.</param>
public sealed record ControlWindow(CpuRenderBackend Backend, ShapeCache Shapes, ControlLook Look, Column Form, ElementHost Host);
