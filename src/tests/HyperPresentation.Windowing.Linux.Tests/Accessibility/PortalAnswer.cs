// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>What the fake portal answers.</summary>
/// <param name="Kind">What the portal does.</param>
/// <param name="Uris">The addresses of the chosen files.</param>
internal sealed record PortalAnswer(PortalAnswerKind Kind, string[] Uris)
{
    /// <summary>Gets keys sent as text before the files, which the chooser passes over.</summary>
    internal string[] OtherKeys { get; init; } = [];
}
