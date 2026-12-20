// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>A layout member that sets a setting of the window: bound to a view model path and, where it says so, written as a plain value.</summary>
/// <param name="Key">The member's name in the layout.</param>
/// <param name="TypeName">The metadata name of the type its values must convert to.</param>
/// <param name="Follow">The name of the controls library's class that follows the values.</param>
/// <param name="About">What the member sets, for messages.</param>
/// <param name="Needed">What its values must be, for messages.</param>
/// <param name="Waiting">
/// The member of the top element's state that holds a plain value until the tree is in a window, such as <c>WaitingTheme</c>; empty
/// when the member can only be bound.
/// </param>
[DebuggerDisplay("WindowMember: {Key}")]
internal readonly record struct WindowMember(string Key, string TypeName, string Follow, string About, string Needed, string Waiting);
