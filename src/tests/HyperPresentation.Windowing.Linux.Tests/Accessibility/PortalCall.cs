// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>A request the fake portal took.</summary>
/// <param name="Method">The method called, <c>OpenFile</c> or <c>SaveFile</c>.</param>
/// <param name="Parent">The identifier of the parent window.</param>
/// <param name="Title">The title of the chooser.</param>
/// <param name="Options">The options, with strings and booleans as text.</param>
/// <param name="Filters">The kinds of file.</param>
internal sealed record PortalCall(string Method, string Parent, string Title, Dictionary<string, string> Options, List<PortalFilter> Filters)
{
    /// <summary>Gets the token the caller chose to name the request.</summary>
    internal string Token => Options["handle_token"];
}
