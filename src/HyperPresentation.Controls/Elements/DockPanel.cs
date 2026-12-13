// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A panel that docks its children to its edges in order, as a window docks its toolbar, status bar and side panes: each child with a
/// <see cref="IElement.Dock"/> side takes its own height or width along that edge of the room left, and the children with no side
/// share what remains from top to bottom.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("DockPanel {Name}: {Children.Count} children")]
public sealed partial class DockPanel : IPanel;
