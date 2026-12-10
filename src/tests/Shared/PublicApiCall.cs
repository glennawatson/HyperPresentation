// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Testing;

/// <summary>One call <see cref="PublicApiFuzz"/> generated.</summary>
/// <param name="Method">The member called.</param>
/// <param name="Receiver">The value it is called on, or <see langword="null"/> for a static member.</param>
/// <param name="Arguments">Its arguments, some of them placeholders the call's scope fills in.</param>
internal sealed record PublicApiCall(MethodInfo Method, object? Receiver, object?[] Arguments);
