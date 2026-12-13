// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One thing a fuzz test does to a command link.</summary>
/// <param name="Kind">The action.</param>
/// <param name="Pick">Which of the commands, or the parameter.</param>
public sealed record CommandStep(CommandAction Kind, int Pick);
