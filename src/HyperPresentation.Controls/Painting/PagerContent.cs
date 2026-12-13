// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a pager shows.</summary>
/// <param name="Page">The current page, from 1.</param>
/// <param name="Count">The number of pages.</param>
/// <param name="Hover">The slot under the pointer, counted from the previous arrow, or -1.</param>
/// <param name="Texts">The page numbers' text, kept between frames.</param>
[DebuggerDisplay("PagerContent: {Page} of {Count}")]
public readonly record struct PagerContent(int Page, int Count, int Hover, NumberTexts Texts);
