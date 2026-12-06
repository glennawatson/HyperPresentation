// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>A kind of file in a request the fake portal took.</summary>
/// <param name="Name">The name the user sees.</param>
/// <param name="Patterns">The glob patterns.</param>
internal sealed record PortalFilter(string Name, string[] Patterns);
