// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>What opening the page in one browser gave.</summary>
/// <param name="Report">The page's report, or <see langword="null"/> when the browser is not installed.</param>
/// <param name="Missing">Why there is no report, or <see langword="null"/> when there is one.</param>
public sealed record PageRunResult(string? Report, string? Missing);
