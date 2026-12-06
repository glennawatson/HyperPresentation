// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>How one request of a Wayland interface is laid out on the wire, as far as the fake compositor needs to read it.</summary>
/// <param name="Name">The interface and the request, such as <c>xdg_toplevel.set_title</c>.</param>
/// <param name="Signature">
/// One letter for each argument: <c>u</c> an unsigned number or object id, <c>i</c> a signed number, <c>s</c> a string,
/// <c>h</c> a file descriptor that travels beside the request, <c>n</c> the id of a new object and <c>N</c> the id of a new object
/// whose interface is the string that came before it.
/// </param>
/// <param name="Created">The interface of the object a <c>n</c> argument makes, or <see langword="null"/> when the request makes none.</param>
internal sealed record WaylandRequestSpec(string Name, string Signature, string? Created);
