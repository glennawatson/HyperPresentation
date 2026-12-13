// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A panel that places its children left to right and starts a new row when the next child does not fit, like a line of words.
/// Each child keeps the size it asks for. Use it for chips, tags, buttons or thumbnails whose number changes.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Horizontal)]
[DebuggerDisplay("WrapPanel {Name}: {Children.Count} children")]
public sealed partial class WrapPanel : IPanel;
