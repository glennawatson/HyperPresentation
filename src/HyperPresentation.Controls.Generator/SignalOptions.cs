// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>What a signal member writes: the member its signal reaches, or a command with its parameter.</summary>
/// <param name="Bind">The view model member, written alone or as <c>bind</c>, or <see langword="null"/>.</param>
/// <param name="Command">The <c>command</c> path, or <see langword="null"/>.</param>
/// <param name="Parameter">The <c>parameter</c> as written, or <see langword="null"/> when there is none.</param>
/// <param name="ParameterBind">The <c>bind</c> path of a parameter written as an object, or <see langword="null"/>.</param>
internal sealed record SignalOptions(WrittenValue? Bind, WrittenValue? Command, WrittenValue? Parameter, WrittenValue? ParameterBind);
