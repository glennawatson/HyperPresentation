// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;

namespace HyperPresentation.Automation;

/// <summary>How a page's window is opened, on the window's thread.</summary>
/// <param name="Make">Makes the window.</param>
/// <param name="Attach">Attaches the app's controls to it.</param>
/// <param name="Options">How long steps wait.</param>
/// <remarks>Internal: only the page opens its windows.</remarks>
internal readonly record struct UiPageOpening(Func<UiPageWindows> Make, Func<DrivenWindow, UiWindow> Attach, UiPageOptions Options);
