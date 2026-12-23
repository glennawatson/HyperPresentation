// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>The windows a page was opened on.</summary>
/// <param name="Platform">The window the page sends input through.</param>
/// <param name="Headless">The headless window behind it, or <see langword="null"/> on the desktop.</param>
/// <remarks>Internal: only the page makes its windows.</remarks>
internal readonly record struct UiPageWindows(DrivenWindow Platform, HeadlessWindow? Headless);
