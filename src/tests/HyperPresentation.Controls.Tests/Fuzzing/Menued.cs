// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>The parts of a session chosen besides its elements.</summary>
/// <param name="Look">The window's look.</param>
/// <param name="Steps">The steps.</param>
/// <param name="Late">The calls the app makes during the session.</param>
/// <param name="Offers">What the window system offers.</param>
/// <param name="Bar">The menus of a menu bar, if any.</param>
/// <param name="Targets">The menus opened on the elements, if any.</param>
internal sealed record Menued(
    UiWindowOptions Look,
    SessionStep[] Steps,
    Testing.ElementCall[] Late,
    Offers Offers,
    MenuSpec[] Bar,
    MenuSpec[] Targets);
