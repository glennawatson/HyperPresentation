// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.App;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Example;
using HyperPresentation.Platform;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;

// The window's size in device pixels, room for the form without crowding it.
const int Width = 820;

const int Height = 640;

using var model = new SettingsViewModel();

using var view = new SettingsView();

var options = new UiWindowOptions("Reading comfort", Width, Height);

// A browser loads its page code here; a desktop has nothing to load.
await PlatformHost.PrepareAsync(CancellationToken.None);

// PlatformHost is the one of the platform project this head references.
using var window = UiApp.Attach(PlatformHost.OpenWindow("hyperpresentation-example", RenderBackendPreference.Gpu, options.Logger), view.Content, options);

using var bindings = view.Bind(model, window.Options.Logger);

// A failure that ends one of the subscriptions below goes to the window's logger.
var onError = LogMessages.SignalFailures(window.Options.Logger);

// The view model's choices restyle the window as they change: its colours and its text size.
using var colours = model.DarkMode.SubscribeSafe(dark => window.Restyle(window.Options with { Palette = SoftPalettes.For(dark) }), onError);

using var sizes = model.TextSize.SubscribeSafe(points => window.Restyle(window.Options with { TextPoints = points }), onError);

using var closing = model.Closing.SubscribeSafe(_ => window.Close(), onError);

// A desktop window is read here until it closes. A browser page cannot hold its thread, so there this follows the page's calls.
await window.RunAsync(CancellationToken.None);
